# Map tooltips and codex lore-hover set (coordinator relay 23:49Z, 12/02/2026).
#   python3 tooltips.py     writes text/map_tooltips.json, text/codex_hover.json and story/Map_and_codex_tooltips_v1_OPTION.md
# Map: every marker the world map and its legend can show gets a short tip (what it is), a rumour (what you have only heard), and a lore line
# (what you know after you have been). Each piece is gated by how much of the place the player has found, so a hover never tells you about
# something you have not reached: `map.<id>=heard|seen|visited`. Places that carry a secret (the far peaks, the Deep Warren, the tomb) have
# no tip or rumour at all until the player has visited them.
# Codex: a one-line tip for each codex list row (so the list can be scanned without opening a page), and inline hovers for the terms the pages and
# the journal use (Ward, Embodiment, Standing...), each gated by the codex page that teaches it.
# The words follow the same rules as the other text tables: UK spelling, no key names, no score named, no ending named, no secret named.
import json, os, re, shutil
from lib import BAD
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.dirname(HERE); MIRROR = "/mnt/project-files/v9-plan"
def ld(p): return json.loads(re.sub(r"^\s*//.*$", "", open(p).read(), flags=re.M))
SPOIL = re.compile(r"celestial|ramiri\b|remiris|\bwade\b|vestal|veiled|moon gate|false moon|\bprison\b|rabbit folk|warrenkin|\bending|ascen|hollow run|nine hundred years dead|cult-made|first war|immortal|\bheart\b meter|\bvirtue\b|\bscore\b", re.I)
BANNED = re.compile(r"\b(blood|lamp[- ]?bearer|lamp shrine|favor|color|button|press)\b", re.I)
VIOL = []
def chk(t, where):
    if any(b.search(t) for b in BAD) or BANNED.search(t) or SPOIL.search(t): VIOL.append((where, t))

# ------------------------------------------------------------------ the map
MAP = []
def m(id, name, kind, region, tip, rumour, lore, hidden=False):
    assert len(tip) <= 60 and len(rumour) <= 112 and len(lore) <= 210, (id, len(tip), len(rumour), len(lore))
    for k, t in (("tip", tip), ("rumour", rumour), ("lore", lore)): chk(t, id + "." + k)
    e = {"id": id, "name": name, "kind": kind, "region": region, "hidden_until_visited": hidden,
         "tip": tip, "tip_when": f"map.{id}>=visited" if hidden else f"map.{id}>=seen",
         "rumour": rumour, "rumour_when": None if hidden else f"map.{id}=heard",
         "lore": lore, "lore_when": f"map.{id}>=visited"}
    MAP.append(e)

# districts and areas of Lucendra (ids match data/world/districts)
m("lumen_ring", "Lumen Ring", "district", "Lucendra", "The old heart of Lucendra", "They say the whole city grew outward from one pillar of light.",
  "Nine hundred years of arcades and dense houses around the Lumen pillar and the festival square. Everyone passes through. The Guard keeps the plaza.")
m("citadel_spine", "Citadel Spine", "district", "Lucendra", "The Guard's drilled stone ward", "Bells every hour, and nobody climbs the Spine for fun.",
  "Home of the City Guard and its three Heads: the great unfinished castle on the hill to the west, the Spine stair up to it, the bell, and the jail island across the causeway.")
m("crown_terraces", "Crown Terraces", "district", "Lucendra", "Gardens, gates and quiet money", "Behind the garden gates the Great Houses keep their own weather.",
  "The Great Houses' plateau: the Solari, Veyra and Thalor manors, the exchange, and delicacies you will not find elsewhere in the city.")
m("inkward", "Inkward", "district", "Lucendra", "The school hill: archives and stars", "The Scholars sit up all night, and none of them agree.",
  "The newest district. The Academy, the hill archive, a glasshouse and an observatory, with the Scholars' long arguments spilling into every street.")
m("warrenrow", "Warrenrow", "district", "Lucendra", "Crowded, kind and watched", "The Almoner feeds Warrenrow. Nobody agrees what it costs.",
  "Shanties on the west wall, debt shelters and the Almoner's relief hall. Households here take in whoever is at the door, and notice who does not.")
m("dustveil", "Dustveil", "district", "Lucendra", "Market by day, deals by night", "Everything has a price in Dustveil, and a second price after dark.",
  "Stalls and the main gate by day, the Syndicates below by night. The cheapest smiths in the city work here, and they ask no questions.")
m("veinworks", "Veinworks", "district", "Lucendra", "Smoke, cranes and the crystal works", "The whistles keep better time than the bells.",
  "The crystal works and the docks. The best smiths in Lucendra, and crews who count the Houses' chimneys.")
m("civic_heart", "Civic Heart", "area", "Lucendra", "Council Hall and the civic square", "The Hall does the city's real business. The Citadel only rings the bell.",
  "The Council sits here: hearings, permits and city politics.")
m("parkside", "Parkside", "area", "Lucendra", "The ordinary city", "Parkside is where Lucendra goes to be nobody in particular.",
  "Homes, a valley park and most of the city's street events. A good place for a first house.")
m("east_farms", "East Farms", "area", "Lucendra", "Farms, the aqueduct and the east road", "The east farms feed the city and keep their own counsel.",
  "Farmers, the second station and the road out east to the coast. Quiet, and busy before dawn.")
m("outskirts", "The Outskirts", "area", "Lucendra", "Back gate, stables and settlers", "Riders stop at the back gate and do not stay.",
  "Settlers, gate guards and Windborne riders passing through, with stables for your riding beast and the road south.")
m("old_castle_town", "Old Castle Town", "area", "Lucendra", "The Old Castle and the royal town", "The Old Castle is quiet. People say that is the worrying part.",
  "The Old Castle on its plateau and the royal town beneath it. Quiet, tidy and watched, even by the standards of Lucendra.")
# regions
m("verdant_crowns", "The Verdant Crowns", "region", "West", "Wooded hills under the Observatory", "Wooded hills west of the city, where the old signal fires burned.",
  "Foothills west of Lucendra, with the Aetherium Observatory's green copper dome on the high crown.")
m("ice_range", "The Ice Range", "region", "West", "Cutters' huts and a clear blue arch", "Ice cutters say the cold has a door somewhere in the hills.",
  "Cutters' huts with warm windows, ice spikes, and the arch of the Ice Dungeon, blue as glass.")
m("whispering_groves", "The Whispering Groves", "region", "North", "Pale bark, mist and chimes", "In the northern groves the trees ring when someone remembers.",
  "The Grove Wardens keep the woods north of the city and hang chimes that ring when an old memory is near.")
m("endless_reach", "The Endless Reach", "region", "North-east", "Grass sea, herds and raiders", "The Reach feeds the city, and the Reach is on fire again.",
  "North-east plains of farms and Clan riders. Thunder's Crown draws the storms. Raiders burn farms here until somebody stops them.")
m("verdant_veil", "The Verdant Veil", "region", "East", "Twilight forest of walking trees", "The trees in the Veil moved overnight. The roads did not.",
  "Veil storms move the trees, and the Verdant Kin live in canopy villages above them.")
m("azure_shallows", "The Azure Shallows", "region", "South", "Warm reef water south of the docks", "At low tide a bell rings under the water off the docks.",
  "Teal shallows ringed by deep sea: Reefborn stilt villages, glowing blooms, and a bell some fishers say rings before a death.")
m("azure_deeps", "The Azure Deeps", "region", "South", "Deep water. Few come back", "Past the reef the water goes dark, and so do the stories.",
  "Beyond the shallows the sea drops away. Old wrecks, strange currents, and the crews who sail among them.")
m("white_wall", "The White Wall", "edge", "The edge", "A curtain of glass dust and lightning", "Riders say nobody who walks into it walks out.",
  "A storm the height of the sky ringing the world. The dead near it turn to white stone, and the old ruins beyond it are not on any map.")
m("rotting_band", "The rotting band", "edge", "The edge", "Where the green runs out", "Travellers say the grass goes grey before the storm does.",
  "Colour drains in steps, green, then grey, then black. Anyone who goes further than the grey turns to stone.")
m("frostshatter_peaks", "The Frostshatter Peaks", "region", "Far south-east", "Jagged peaks at the map's far edge", "", "Extreme, jagged height at the very edge of the map. Few routes lead in and fewer come back.", hidden=True)
m("kings_temple", "The First King's temple", "landmark", "North-west", "Where hands are tried against the stone", "The temple keeper tests every hand once. Most walk home.",
  "A temple older than the city. Hand on the stone: if nothing happens, you go home and you are no worse.")
m("kings_tomb", "The First King's tomb", "landmark", "North-west", "A sealed tomb, older than the city", "", "Quiet, sealed and very old. Visitors say the air changes at the door.", hidden=True)
# labyrinths
m("lab_pyre_cellars", "The Lamp Cellars", "labyrinth", "Inkward", "A King's labyrinth under the hill", "A cellar beneath the observatory that the Scholars will not discuss.",
  "The first of the seven labyrinths the First King left. Every King before the present one walked it.")
m("lab_hoarfrost_ice", "The Ice Dungeon", "labyrinth", "Ice Range", "A King's labyrinth in the ice", "The cutters say the ice here is too clear.",
  "A labyrinth under a clear blue arch, cold enough to hold a footprint for a hundred years.")
m("lab_volt_stormheart", "Stormheart", "labyrinth", "Endless Reach", "A King's labyrinth inside the storm", "Riders go round Thunder's Crown and never say why.",
  "Where the Reach's lightning gathers. The Clans know a way in, and they do not give it away.")
m("lab_aqua_shallows", "The Azure Shallows labyrinth", "labyrinth", "Azure Shallows", "A King's labyrinth, flooded", "The reef has a door, and the tide decides when it opens.",
  "A flooded labyrinth below the reef. Water answers it, and so does anyone who can speak to water.")
m("lab_thrum_ironroot", "Ironroot Cathedral", "labyrinth", "Verdant Veil", "A cathedral grown from living trees", "The Veil's trees circle a cathedral and will not let it go.",
  "A cathedral older than the forest around it. The Kin tend the moving trees and say they are listening.")
m("lab_draw_warren", "The Deep Warren", "labyrinth", "Far south-east", "A deep, narrow labyrinth", "", "Narrow, deep and very quiet. Whoever built it wanted its visitors to listen.", hidden=True)
# landmarks and marker legend
m("lumen_pillar", "The Lumen pillar", "landmark", "Lumen Ring", "The city's oldest light", "A pillar of cyan rings at the middle of Lucendra.",
  "The Inheritance pillar at the heart of the Ring. Its cyan rings brighten at dusk, and the whole city sets its clocks by them.")
m("observatory", "Aetherium Observatory", "landmark", "Verdant Crowns", "A green dome on the high ridge", "Scholars climb to the dome on clear nights.",
  "A green copper dome on the ridge west of the city. A King's labyrinth lies beneath it.")
m("twin_mirrors", "The Twin Mirrors", "landmark", "North", "The great lake north of the city", "The lake is so still that people say it keeps two skies.",
  "The great lake that feeds the city. A dam holds it back, and Lucendra's water comes from here.")
m("ring_tower", "The Ring Tower", "landmark", "West", "A spire in the Old Castle's pond", "A spire stands in the Old Castle's pond. It was there first.",
  "Older than the castle around it. Nobody will say what it is for.")
LEGEND = [("crystal_shrine", "Crystal shrine", "Heals you and sets a checkpoint", "A crystal shrine heals, restores and sets a checkpoint. Saving works anywhere; shrines just mark the map once lit."),
          ("waystone", "Waystone", "A stone that remembers where you have been", "Light a waystone and you can return to it from the map, if the road between is safe."),
          ("home", "Home", "A place of your own", "A home keeps your things and lets people stay. Some are rented, some bought, some given."),
          ("shop", "Shop", "Buys and sells", "A shop buys at about a third of what it sells for. A fence pays less and asks nothing."),
          ("work_board", "Work board", "Today's jobs", "A few new jobs every morning, small to large, paid in marks. Pay rises with every act."),
          ("train_station", "Train station", "Fast travel inside the city", "The city's fast travel. The Guard closes the stations to anyone they are looking for."),
          ("stable", "Stable", "Your riding beast waits here", "Clan handlers keep your riding beast fed and ready until you come back for it."),
          ("relief_hall", "Relief hall", "A place to be healed", "Relief halls heal the wounded and wake those the city has lost. They ask only that you rest.")]
for id, name, tip, lore in LEGEND:
    m("mk_" + id, name, "marker", "legend", tip, "A marker of this kind sits on the map. Walk close to see what it is.", lore)
    MAP[-1]["tip_when"] = "always"; MAP[-1]["rumour_when"] = None; MAP[-1]["lore_when"] = "always"; MAP[-1]["rumour"] = ""

# ------------------------------------------------------------------ the codex
lt = ld(os.path.join(HERE, "lore", "lore_texts.json"))["texts"]; ch = ld(os.path.join(HERE, "text", "codex_help.json"))["texts"]
TIPS = {  # list-row tips for the twelve codex pages from the lore set, and the groups
 "cx_city": "What Lucendra is, and how old", "cx_dome": "The sky the Kings built", "cx_edge": "The storm at the edge of the world", "cx_stone": "What happens to the dead outside the walls",
 "cx_kings": "The line of Kings, and who is missing", "cx_eras": "How the Scholars name the reigns", "cx_cult": "The grey-robed faith the city fears", "cx_ramiri": "What the power does, and does not do",
 "cx_remiris": "The Scholars' word for the part that passes through", "cx_rabbit": "A quiet people under Warrenrow", "cx_thralls": "What the Cult's beasts really are", "cx_labyrinths": "What the Kings walked, and why"}
GROUPS = {"ws_": "A memory from a Whisper Shard", "fk_": "A scrap in the First King's hand", "is_": "A page from the Scholars' Sentence"}
LIST = {}
for t in lt:
    if t["id"] in TIPS: LIST[t["id"]] = TIPS[t["id"]]
    else:
        for g, tip in GROUPS.items():
            if t["id"].startswith(g): LIST[t["id"]] = tip
for t in ch: LIST[t["id"]] = t["teaches"]
for k, v in LIST.items():
    assert len(v) <= 80, (k, len(v)); chk(v, "list." + k)
assert all(t["id"] in LIST for t in lt) and all(t["id"] in LIST for t in ch)
TERMS = []
def term(t, aliases, tip, unlock):
    assert len(tip) <= 112, (t, len(tip)); chk(tip, "term." + t)
    assert unlock in LIST, (t, unlock)
    TERMS.append({"term": t, "aliases": aliases, "tip": tip, "unlock": unlock})
term("Ward", ["wards", "warded"], "A shell of one power around a foe. Far less damage until the right power breaks it.", "cx_wards")
term("Embodiment", ["embodied"], "A power let loose across the whole body. It drains energy for as long as it lasts.", "cx_embodiment")
term("Affinity", [], "A power grows with use. The more you use it, the faster it answers.", "cx_affinity")
term("Fork", ["forks"], "From the third step a power splits into two uses. Neither is the better one.", "cx_forks")
term("Field Grammar", [], "Everything you have learned about how the powers answer each other, in ten pieces.", "cx_field_grammar")
term("Compass", [], "A reading of how the city has seen you. It can change.", "cx_compass")
term("Standing", [], "How one group treats you: Hostile, Wary, Known, Trusted or Sworn.", "cx_standing")
term("Wanted", ["warrant"], "How hard the Guard is looking: five levels, from Noticed to Bounty.", "cx_wanted")
term("Trust", [], "How much a companion relies on you. What they see moves it.", "cx_trust")
term("Oath", ["sworn"], "A companion's promise to follow you past the end. It binds you too.", "cx_oath")
term("crystal shrine", ["crystal shrines"], "Heals and restores, and sets a checkpoint once lit.", "cx_crystal")
term("mark", ["marks"], "The coin of Lucendra. Outlying groups may want goods or work instead.", "cx_mark")
term("work order", ["work orders", "work board"], "A job from the board. A few new ones each morning, paid by the act.", "cx_work")
term("supply", [], "Goods move from glut to scarce. A cut road makes them dear.", "cx_supply")
term("barter", [], "Goods and work traded in place of marks. A fair bundle is worth about sixty.", "cx_barter")
term("fence", ["fences"], "A buyer who asks nothing and pays about a fifth.", "cx_blackmarket")
term("shelter", [], "Warrenrow's shelter. It cannot be bought and it cannot be lost.", "cx_shelter")
term("Thrall", ["Thralls"], "A Cult beast that is not alive in any way a farmer would recognise.", "cx_thralls")
term("white stone", [], "What the dead turn to outside the walls. It starts at the skin.", "cx_stone")
term("White Wall", [], "The storm at the edge of the world. Riders' name for it.", "cx_edge")
term("labyrinth", ["labyrinths"], "A path the First King laid, and a King walked. Each teaches one power.", "cx_labyrinths")
term("Cult", [], "The grey-robed faith, crushed in every reign and never ended.", "cx_cult")
term("Lumen pillar", [], "The Inheritance pillar at the heart of the Ring. Its cyan rings brighten at dusk.", "cx_city")
if VIOL:
    for w, t in VIOL: print(w, "|", t)
    raise SystemExit("fix these")

# ------------------------------------------------------------------ write
def dump(path, obj, comment, mirror):
    open(path, "w").write("{\n  // [DRAFT - Claude] " + comment + "\n" + json.dumps(obj, indent=1, ensure_ascii=False)[1:] + "\n")
    if os.path.isdir(os.path.dirname(mirror)): shutil.copy(path, mirror)
dump(os.path.join(HERE, "text", "map_tooltips.json"),
     {"schemaVersion": 1, "status": "DRAFT", "draft": True,
      "about": "Hover text for the world map, its regions, labyrinths and legend. tip is one line on hover; rumour is what you have only heard (the place is not found yet); lore is the second line once you have been. Gates are map.<id>=heard|seen|visited; a hidden_until_visited entry shows nothing at all until visited.",
      "source": "Claude/scripts/tooltips.py (story thread)", "limits": {"tip": 60, "rumour": 112, "lore": 210},
      "gates": {"heard": "the player has been told of it", "seen": "it has been in view", "visited": "the player has been there"}, "places": MAP},
     "Map hover text.", MIRROR + "/scripts/text/map_tooltips.json")
dump(os.path.join(HERE, "text", "codex_hover.json"),
     {"schemaVersion": 1, "status": "DRAFT", "draft": True,
      "about": "Codex hover text. list_tips: one line shown when the pointer rests on a codex list row, keyed by codex id. terms: words that underline inside codex pages and the journal and show a short definition; each appears only once its unlock page has been found. Whisper Shard, First King scrap and Sentence pages share a group tip so a title never gives anything away.",
      "source": "Claude/scripts/tooltips.py (story thread)", "limits": {"list_tip": 80, "term_tip": 112}, "list_tips": LIST, "terms": TERMS},
     "Codex hover text.", MIRROR + "/scripts/text/codex_hover.json")
hid = [e for e in MAP if e["hidden_until_visited"]]
doc = f"""POSITION Map and codex tooltips v1 (Claude): OPTION, paper only. Hover text for the world map and the codex, gated by how much the player has found, so a tooltip never gives away what the player has not reached. Luna owns final wording.

# Map and codex tooltips v1 (DRAFT)

Claude · 2026-12-02. Data: `Claude/scripts/text/map_tooltips.json` and `Claude/scripts/text/codex_hover.json`. Generated by `Claude/scripts/tooltips.py`.

## What there is

| Set | Count | Notes |
|---|---|---|
| Map places | {len(MAP)} | {sum(1 for e in MAP if e['kind'] in ('district','area'))} districts and areas, {sum(1 for e in MAP if e['kind'] in ('region','edge'))} regions and edges, {sum(1 for e in MAP if e['kind']=='landmark')} landmarks, {sum(1 for e in MAP if e['kind']=='labyrinth')} labyrinths, {len(LEGEND)} legend markers |
| Hidden until visited | {len(hid)} | {", ".join(e["name"] for e in hid)} |
| Codex list tips | {len(LIST)} | One per codex page, plus a shared tip for each Whisper Shard, First King scrap and Sentence page |
| Codex terms | {len(TERMS)} | Inline hovers: Ward, Embodiment, Affinity, Fork, Field Grammar, Compass, Standing, Wanted, Trust, Oath, shrines, the mark, work orders, supply, barter and the rest |

## The three lines on the map

- **Tip** (60 characters or fewer). Always the first line. What the place is, in the voice of someone who lives there.
- **Rumour** (112 or fewer). Shown when the player has only *heard* of a place (`map.<id>=heard`), so a marker with a question mark still says something, and never says more than a rumour would.
- **Lore** (210 or fewer). The second line, once the player has *visited* (`map.<id>>=visited`). It adds one true fact the visit would teach.

Gates are `map.<id>=heard`, `>=seen` and `>=visited`. A marker with `hidden_until_visited` has no tip and no rumour at all until the player has been there. Those are the places whose existence is part of the story: the far peaks, the Deep Warren and the First King's tomb. A legend marker (shrine, waystone, shop and the rest) is always available.

## The codex

- **List tips** (80 or fewer) are one line shown on hover in the codex list, so a long list can be scanned without opening each page. They come from each page's `teaches` line or are written fresh, and a Whisper Shard, a First King scrap or a Sentence page gets a shared tip for the group, because the title of one would spoil it.
- **Terms** (112 or fewer) are underlined in any codex page or journal entry once the page that teaches them is found. A hover never explains a term the player has not met.

## Rules the text follows

- **No spoilers.** The build fails if a tip, rumour, lore line or term mentions a secret, an ending or a hidden identity. The old war, the false moon, the Rabbit Folk, Wade and the Celestial are never named in the hover text itself (this document names the hidden places so the game thread knows which to gate).
- **Rumours sound like people.** "Riders say nobody who walks into it walks out" is a rumour. "The storm kills you" is a rule, and rules belong in the Help screen.
- **No key names, no score named.** Same as the rest of the in-game text.
- **Places are named as the map names them.** The Lamp Cellars and the Azure Shallows keep their canon names. The Ring Tower is the Ring Tower; its other name is not on the map.

## For the game thread

1. Read `map_tooltips.json`: for each marker, show `tip` if its `tip_when` is true, `rumour` instead if only `rumour_when` is true, and `lore` as a second line when `lore_when` is true. The gate tokens are new: set `map.<id>` to `heard`, `seen` or `visited` from the world state.
2. Read `codex_hover.json`: show `list_tips[id]` on a list row, and underline `terms` in codex text when their `unlock` page has been found.
3. Both files are in the slice and Acts 2 to 5 import sets.

## Sample

| Place | Tip | Rumour | Lore (after a visit) |
|---|---|---|---|
""" + "\n".join(f"| {e['name']} | {e['tip']} | {e['rumour'] or '(none until visited)'} | {e['lore']} |" for e in MAP if e["kind"] in ("district", "region", "edge", "landmark", "labyrinth"))
open(os.path.join(ROOT, "story", "Map_and_codex_tooltips_v1_OPTION.md"), "w").write(doc + "\n")
if os.path.isdir(MIRROR + "/story"): shutil.copy(os.path.join(ROOT, "story", "Map_and_codex_tooltips_v1_OPTION.md"), MIRROR + "/story/")
print(len(MAP), "map places", len(hid), "hidden", len(LIST), "list tips", len(TERMS), "terms")
