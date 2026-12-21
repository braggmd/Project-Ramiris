# World codex and map text (2026-12-04, coordinator relay 01:48Z). Codex pages for the 11 regions outside Lucendra, their
# landmarks, settlements, camps and sites, the eight waystones and the seven labyrinth doors, plus map rumour lines for
# regions the player has only heard of. Ids are the world map's (code/map/map.json, gen_map.py, patch 0006), so the built
# world wins. Looks follow the art thread (art/World_regions_and_edges_v1, art/Region_climate_art_v1); facts follow
# systems/Regions_and_open_world_v1. Writes text/world_codex.json and story/World_codex_and_map_text_v1_OPTION.md.
# Gates: map.<id>=heard (rumour), >=seen (tip), >=visited (codex); act4 lines need act4.districts_dark. Spoiler-safe: no
# word on what the tomb holds, what sits in the sky, or the Warrenkin before they are found.
import json, os, re, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import BAD, no_three
HERE=os.path.dirname(os.path.abspath(__file__)); ROOT=os.path.dirname(HERE)
X=BAD+[re.compile(p,re.I) for p in [r"\bfavou?r\b",r"\bcolou?r\b",r"\bposture\b",r"\bcombo\b",r"\blamp-?bearer\b",r"\bblood\b",
  r"\b(temperance|chastity|diligence|kindness|charity|humility|patience)\b",
  r"\b(Celestial|prison|vessel|Unknown|Ramiris|Wade|regression|moons?|Cassius|Shadow|five fingers|seal stone|Ascension)\b",
  r"\b[\w']+,\s+[\w']+,\s+(and\s+|or\s+)?[\w']+\b"]]
ERR=[]
def lint(t,w,cap):
    try:
        for b in X: assert not b.search(t),(w,t,b.pattern[:24])
        no_three(w,t); assert len(t)<=cap,(w,len(t),cap,t)
    except AssertionError as e: ERR.append(e.args)
    return t
MAP=json.load(open(os.path.join(ROOT,"code","map","map.json")))
RID={r["id"] for r in MAP["regions"]}
# ---------- regions ----------
R={}
def region(id,tip,land,people,danger,rumours,act4,old_tooltip=None):
    assert id in RID,id
    R[id]=dict(id=id,name=next(r["name"] for r in MAP["regions"] if r["id"]==id),
      tip=lint(tip,id+".tip",60),land=lint(land,id+".land",320),people=lint(people,id+".people",320),danger=lint(danger,id+".danger",260),
      rumours=[dict(who=w,line=lint(l,id+".rumour",112)) for w,l in rumours],act4=lint(act4,id+".act4",210),
      gates={"rumour":f"map.{id}=heard","tip":f"map.{id}>=seen","codex":f"map.{id}>=visited","act4":"act4.districts_dark"},
      aliases=[old_tooltip] if old_tooltip else [])
region("old_castle","The royal town and the knights' halls",
 "Outside the wall on its raised hill, the Old Castle looks down on a town that grew up around its feet. A spire stands out in the castle pond, reached by one causeway.",
 "Royal townsfolk who think the city below is new money. The knights of the old halls, who keep their own counsel and their own doors.",
 "Low on the roads. The knight halls are another matter: they don't arrest trespassers. They remember them.",
 [("Ring stall-keeper","The knights up at the Old Castle still swear to the King. He hasn't come down in years."),
  ("Guard","There's a tower in the castle pond. One causeway in. Nobody I know has crossed it.")],
 "The royal town shutters early. The knights walk the walls at night, and they let in anyone who knocks the right way.","old_castle_town")
region("verdant_crowns","Wooded hills under the Observatory",
 "A small range of wooded hills close to the wall, capped by the Aetherium Observatory's green dome. Quarries bite into the slopes, and the survey roads run between them.",
 "Quarry crews and Scholars from the Observatory, and city families who walk up on rest days. Mattis Glen keeps the survey line.",
 "The gentlest land outside the wall. Wolves in the high woods, and lately hooded men tending lamps that make the wrong smoke.",
 [("Scholar","The Observatory has a cellar older than the dome. The Scholars stopped going down."),
  ("Quarry hand","Somebody's lighting lamps along the ridge at night. Seven of them. In a line.")],
 "The survey line is dark now. Families still climb to the dome, to look back at the city and count the lights that are left.","verdant_crowns")
region("ice_range","Cutters' huts and a clear blue arch",
 "A cold range toward the coast, where the snow never quite melts. Ice cutters work the high lakes and carry the blocks down to the city's ice-houses.",
 "Cutters in warm huts, and a few hermits who like the cold better than people. Old Brannoch has lived up here longer than anyone can say.",
 "Cold that kills the careless. Skirler flocks roost on the cliffs. Under the blue arch lies a King's labyrinth, and the cold in there is older.",
 [("Ice-house porter","The cutters stopped coming down. The ice-houses are half empty."),
  ("Old woman at the gate","There's an arch of blue ice up in the range. Clear as glass. Something sleeps under it.")],
 "The toll road is open again, and the cutters carry ice down for nothing to the districts that have no cold of their own.","ice_range")
region("kings_tomb","A sealed tomb, older than the city",
 "Beside the twin lakes the ground rises to the temple where children put their hands on the stone, and beyond it a tomb that was sealed before Lucendra had a name.",
 "Nobody lives there. Pilgrims come to the temple on Stone Day. Nobody comes to the tomb.",
 "The temple road is safe. The tomb is shut, and the city keeps it that way.",
 [("Pilgrim","The tomb past the temple has never been opened. Not once. Not by anyone."),
  ("Child at the temple","My brother says if you knock on the tomb door, someone knocks back.")],
 "The temple keepers keep a lamp in the tomb door now, and pray at it, which they never used to do.","kings_tomb")
region("whispering_groves","Pale bark, mist and chimes",
 "A buffer of pale woodland between the city and the lakes. Chimes hang in the branches, and when the Chime Storms come the trees ring in patterns that mean something.",
 "The Grove Wardens and their Matron, Silverwhisper. They keep the old roads clear and the Whisper Shards safe. Sorrel tracks the storms.",
 "Low to middling. Grey wolves follow the chime. A grey ring of dead trees spreads from something buried at its middle.",
 [("Grove Warden on the road","Listen in the Groves when the wind turns. The trees are saying something, and it isn't to us."),
  ("Inkward student","There are shards in the Groves that remember things. Somebody's digging them up.")],
 "The Wardens have pulled back to their village and ring every chime at once each night, so the city can hear them and know they're there.")
region("twin_mirrors","The great lakes past the wall",
 "Two still lakes beyond the walls, joined by a dam the First War built. On calm days they hold the sky so well that the boats seem to float on nothing.",
 "Dam keepers who have watched the same sluice for three generations, fishers on the shore, and a grove road running along the bank.",
 "Quiet water hides deep cold. Somebody holds the cliff caves on the lake shore and doesn't welcome visitors.",
 [("Fisher","The dam's older than the city. My grandfather said there's a door in it that only opens from the other side."),
  ("Dam keeper's boy","The upper lake's that still, you can see two of everything.")],
 "The keepers hold the sluice shut against the flood from the hills, and the lakes have stopped mirroring anything at all.","twin_mirrors")
region("endless_reach","Grass sea, herds and raiders",
 "A golden grass sea beyond the lakes and the wall, broken by craters from the First War and crossed by Herd's Highway. Over all of it stands Thunder's Crown, where the storms are born.",
 "The Windborne Clans under Khaness Stormrider, farm towns like Kettle Ford and Two Wells, and the Thunderhoof herds that the Clans follow.",
 "Middling and open. Thunderstep storms charge the craters. Pack Hunters run the caravans, and bandit camps sit in the tall grass.",
 [("Clan trader","Out on the Reach the storms hit the same hill every night. The Clans call it the Crown."),
  ("Farm wife at market","Caravans from the Reach come in late or not at all. Something runs them in the grass.")],
 "The outer farms empty toward the wall. The Clans ride between them and the grass, and only one of the two can be saved.","endless_reach")
region("east_farms","Farms, the aqueduct and the farm road",
 "Fields and orchards outside the gate, cut by the aqueduct and the farm road. Most of what the city eats grows here, within sight of the gate.",
 "Farm families who sell at the Ring market before dawn, and carters who know every rut of the farm road.",
 "The healing band: a fall here is a bruise. Lately, things come out of the ditches at dusk.",
 [("Carter","The farm road's quiet now. Too quiet for harvest."),("Market farmer","Lost two hens and a dog this month. Didn't hear a thing.")],
 "The farm families have come inside the wall. The fields are still there, and nobody is there to bring them in.","east_farms")
region("verdant_veil","Twilight forest of walking trees",
 "A vast forest where it is always twilight under the canopy. The Veil Storms move the trees, and the paths with them. Ironroot Cathedral grows at its heart.",
 "The Verdant Kin, who live in the canopy villages under Elder Thornwhisper. Lirael Mossvein heals for them, and Bryn knows the bark roads.",
 "High. The path you walked in on may not be there when you walk out. Something is poisoning the springs.",
 [("Herbalist","The Kin sell medicine that works. Lately they've stopped selling. Sickness in the canopy, they say."),
  ("Lost carter","I followed the same path into the Veil twice. It went somewhere different both times.")],
 "The Kin hold the Veil's edge while they carry their sick to safety. The trees stand still for them, mostly.","verdant_veil")
region("azure_expanse","Warm reef water and the deep beyond",
 "The sea below the city in three depths. The warm Shallows ring the reef, the Veils drop beyond, and below them lies the Abyssal Graveyard. Saltmouth sits where the river meets it.",
 "The Reefborn on their stilt villages, the Drowned Legion and their ships, and the Stormcallers, who bless the drowned and rob the living.",
 "The Shallows are middling. The deeps are not. War-Currents can carry a boat out past rescue in an hour.",
 [("Dock porter","Reefborn divers can hold their breath for a whole song. They say so, anyway."),
  ("Old sailor","There's a bell under the bay that rings by itself. I've heard it. So has every drunk in Saltmouth.")],
 "Saltmouth has become a harbour for anyone who can still pay a boat. The three sea groups sail together, or not at all.","azure_shallows")
region("frostshatter_peaks","Jagged peaks at the map's far edge",
 "Peaks so high and jagged they seem to hold up the edge of the world. Shard-white stone and a frozen waterfall. Higher still, an anchor stone ringed with blue light.",
 "Nobody, the maps say. The maps are wrong about that.",
 "The hardest land there is, near the rotting edge. Blizzards, drops with no bottom, and things that climb out of the storm.",
 [("Ice cutter","Past the range there are peaks nobody's ever climbed. Some nights, there are lights up there."),
  ("Hunter","Saw a blue ring on a stone in the far peaks. It hummed. I didn't go closer.")],
 "From the peaks you can see the whole haven at once: the green, the city at its middle, and the storm wall all round.","frostshatter_peaks")
assert len(R)==11

# ---------- places (landmarks, settlements, camps, sites, the island door) ----------
P={}
def place(id,line,rumour=None):
    p=next(x for x in MAP["places"] if x["id"]==id)
    P[id]=dict(id=id,name=p["name"],kind=p["kind"],region=p["region"],codex=lint(line,id,200),
      rumour=lint(rumour,id+".rumour",112) if rumour else None,gates={"rumour":f"map.{id}=heard","codex":f"map.{id}>=visited"})
place("w_old_castle","The Old Castle on its raised hill, outside the wall. The kings lived here before the Citadel was built, and the knights never left.")
place("w_ring_tower","A spire in the castle pond with a single causeway. The door at its foot has no handle on this side.","There's a tower in the castle pond with a door and no handle.")
place("w_dam","The First War's dam between the two lakes. Three generations of keepers have worked its sluice.")
place("gr_road","The grove road along the lake. The Wardens keep it clear, and the blight keeps trying to take it back.")
place("gr_sorrel","Sorrel's clearing, where she maps the Chime Storms on bark with a burnt stick.")
place("gr_hollow","A hollow where every tree carries a chime. In a storm the sound comes from everywhere at once.","There's a hollow in the Groves that sings when the wind's right.")
place("gr_post","A listening post from the First War, cut into the hill. The shaft goes down further than any rope you'll find.")
place("gr_thieves","A camp of diggers with Inkward cuffs and Cult tools. They are looking for shards, and they break most of what they find.")
place("gr_kaelin","A quiet clearing where Kaelin sits to listen to the Shards. She'll want you to whisper.")
place("gr_blight","A ring of grey trees that stopped living without falling down. It grows a pace a week.","The grey's spreading in the Groves. A pace a week, the Wardens say.")
place("gr_storm","The hollow where the Chime Storms gather. Stand where the notes cross and the ground gives something up.")
place("w_hollin_farm","Hollin's Farm. Stone walls, a good well and a family that's kept both for five generations.")
place("w_two_wells","Two Wells, named for the one that's sweet and the one that isn't. Ask which before you drink.")
place("w_millbrook","Millbrook. The mill still turns, and the miller still overcharges.")
place("w_redfield","Redfield, named for its poppies. The Clans graze their herds here in late summer.")
place("w_kettle_ford","Kettle Ford, where Herd's Highway crosses the river. It burned once, and the yards still smell of it.")
place("w_ashby_cross","Ashby Cross, a crossroads inn and three houses that lean on it.")
place("w_camp_ash_hounds","A burned mill on the plain. The men who hold it now call themselves the Ash Hounds.","Bandits took the burned mill on the plain. They call themselves the Ash Hounds.")
place("w_camp_grey_choir","A chapel half sunk in the grass. Something sings in it at night. It isn't a choir.","There's singing in the sunken chapel on the plain. Nobody living goes to services there.")
place("w_camp_tallow_men","Caves in the lake-shore cliff. The men inside render something into tallow, and they don't say what.","The cliff caves by the lake smell of tallow. Don't ask what they're boiling.")
place("w_camp_redcaps","A stockade in the tall grass, its stakes painted red. The Redcaps take a toll from anyone who walks by.","The Redcaps' stockade is in the tall grass. You'll hear them before you see them.")
place("w_saltmouth","Saltmouth, the port where the river meets the sea. Every boat in the Expanse ties up here sooner or later.")
place("w_reef","The reef ringing the Shallows. Focusing Blooms open on it at dusk, and the Reefborn dive between them.")
place("w_warren_falls","A waterfall frozen solid in the far peaks. Behind the ice there's a dark shape the width of a door.","In the far peaks there's a waterfall frozen solid, and something dark behind the ice.")
place("rc_obs","The quarry under the Observatory's dome. The Scholars owe the quarry money, and the quarry has started sending men to collect.")
place("rc_shrine","A hill shrine with a crypt under it. Somebody has moved into the crypt and taken the shrine with it.")
place("rc_dam","The sluice gear on the Twin Mirrors dam. It takes four keepers to turn and one fool to jam.")
place("rc_ford","The yards at Kettle Ford, burned black and rebuilt half way.")
place("rc_foal","An iron ring standing in the grass, old as the craters. Storm foals are born near it, the Clans say.")
place("rc_mouth","The river upstream of Saltmouth, where something is clogging the water with black sludge.")
place("rc_storm","Vasha's ship, a Stormcaller hull with a crew of three and a ransom on its deck.")
place("rc_heal","A great tree in the Veil where the Kin bring their sick to listen. It answers, sometimes.")
place("rc_path","A path in the Veil that moved one night and never moved back.")
place("rc_road","An ice bridge across the storm gap in the far peaks. It holds, until it doesn't.")
# ---------- labyrinth doors (spoiler-light: what the door looks like and whose it is) ----------
LAB={"w_lab_pyre":"A cellar under the Observatory, older than the dome. The lamps down there were cold for a long time.",
 "w_lab_hoarfrost":"A clear blue arch in the ice range, and a stair down under the ice.",
 "w_lab_volt":"A door under Thunder's Crown, where the storms strike every night. It opens in the lightning.",
 "w_lab_aqua":"A King's labyrinth under the warm Shallows, flooded and lit by the reef.",
 "w_lab_thrum":"A cathedral grown from living trees at the heart of the Veil. It hums when you stand inside.",
 "w_lab_dawnlight":"The temple where children put their hands on the stone, and the tomb that lies beyond it.",
 "w_lab_draw":"A narrow way down in the far peaks. It goes deeper than the mountain is tall."}
for k,v in LAB.items():
    p=next(x for x in MAP["places"] if x["id"]==k)
    P[k]=dict(id=k,name=p["name"],kind="labyrinth",region=p["region"],codex=lint(v,k,200),rumour=None,gates={"codex":f"map.{k}>=seen"})
# ---------- waystones ----------
W={"waystone_whispering_groves":"The Wardens' village stone, set in the roots of the oldest tree. Its chime rings when you touch it.",
 "waystone_verdant_crowns":"A survey stone on the Crowns road, older than the survey. It remembers every walker.",
 "waystone_ice_range":"A stone by the cutters' huts, warm to the touch however cold the night.",
 "waystone_twin_mirrors":"The dam's stone, set into the First War's masonry. The keepers polish it for luck.",
 "waystone_endless_reach":"A standing stone on Herd's Highway. The Clans tie ribbons to it and never say why.",
 "waystone_east_farms":"A field stone the farmers plough round. It has been there longer than the farms.",
 "waystone_verdant_veil":"The Veil stone, the one thing in the forest that never moves.",
 "waystone_azure_expanse":"Saltmouth's stone on the harbour wall. Sailors touch it before they sail and after they come home."}
WS={}
for k,v in W.items():
    w=next(x for x in MAP["waystones"] if x["id"]==k)
    WS[k]=dict(id=k,name=w["name"],region=w["region"],codex=lint(v,k,160),lit=lint("The stone wakes under your hand and remembers you.",k+".lit",80),flag=w["flag"])
assert len(WS)==len(MAP["waystones"])
missing=[p["id"] for p in MAP["places"] if p["id"] not in P]
assert not missing, missing
# ---------- the cartographers (sell a region's chart) ----------
CART={"inkward_cartographer":["Charts of everything the Scholars have walked. Forty marks a sheet, and I won't haggle.","That region? Here. Mind the edges. We guessed the edges."],
 "saltmouth_chart_seller":["Sea charts, Reach charts, Veil charts if you're brave. Forty a sheet.","Drawn by sailors. Accurate, mostly. The sea monsters are decoration."]}
for k,v in CART.items():
    for l in v: lint(l,k,100)
for e in ERR: print("LINT",e)
assert not ERR
OUT={"schemaVersion":1,"draft":True,"status":"DRAFT, story thread (Claude) 2026-12-04",
 "about":"World codex and map text keyed to data/world/map.json ids. Regions: tip (hover), land, people and danger (codex page), rumours (map 'Rumoured' state, one picked per hear), act4 (replaces danger once the districts go dark). Places: codex line and optional rumour. Waystones: codex line and the 'lit' toast. aliases name the older map_tooltips.json id the same place used.",
 "regions":list(R.values()),"places":list(P.values()),"waystones":list(WS.values()),"cartographers":CART}
json.dump(OUT,open(os.path.join(HERE,"text","world_codex.json"),"w"),indent=1,ensure_ascii=False)
L=["POSITION World codex and map text v1 (Claude): OPTION, paper only. Words are DRAFT for Luna.","",
"# World codex and map text (v1, DRAFT)","",
"Claude, story thread, 2026-12-04 (coordinator relay 01:48Z). Made by `scripts/world_codex.py`; data in `scripts/text/world_codex.json`. Ids come from the world map (`code/map/map.json`, patch 0006), so the built world wins. Looks follow the art thread's region views.","",
f"{len(R)} regions, {len(P)} places ({len(LAB)} labyrinth doors), {len(WS)} waystones, {sum(len(r['rumours']) for r in R.values())} map rumours, and the two cartographers.","",
"**Gates.** A rumour shows at `map.<id>=heard` (the map's Rumoured state). The hover tip shows at `>=seen`, and the codex page at `>=visited`. The Act 4 line replaces the danger line once `act4.districts_dark` is set. Nothing names what the tomb holds or who lives in the far peaks before the player finds out.",""]
for r in R.values():
    L+=[f"## {r['name']} (`{r['id']}`)","",f"**Tip:** {r['tip']}","",f"- **The land.** {r['land']}",f"- **People.** {r['people']}",f"- **Danger.** {r['danger']}",f"- **Act 4.** {r['act4']}","","Rumours:"]
    L+=[f"- {x['who']}: \"{x['line']}\"" for x in r["rumours"]]
    pl=[p for p in P.values() if p["region"]==r["id"]]
    ws=[w for w in WS.values() if w["region"]==r["id"]]
    if pl or ws:
        L+=["","| Place | Kind | Codex | Rumour |","|---|---|---|---|"]
        L+=[f"| {p['name']} (`{p['id']}`) | {p['kind']} | {p['codex']} | {p['rumour'] or ''} |" for p in pl]
        L+=[f"| {w['name']} (`{w['id']}`) | waystone | {w['codex']} | |" for w in ws]
    L.append("")
L+=["## Cartographers","",*[f"- `{k}`: " + " / ".join(v) for k,v in CART.items()],"",
"## For the map thread","",
"- **Old ids.** `text/map_tooltips.json` (v1 hover text) used `old_castle_town`, `azure_shallows` and `lab_*` ids. Each region here lists its old id under `aliases`, and the labyrinth doors use your `w_lab_*` ids. The new file wins where the two overlap.",
"- **Waystone toast.** Each waystone has a `lit` line for the moment it wakes.",
"- **Not on the map yet:** the Mire (Act 3, dialogue only), Clan camps as travel points, and the Spire gate. I'll write their entries when they get ids.",""]
open(os.path.join(ROOT,"story","World_codex_and_map_text_v1_OPTION.md"),"w").write("\n".join(L))
print("regions",len(R),"places",len(P),"waystones",len(WS))
