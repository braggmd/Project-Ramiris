# Move list and codex entries for the 18 weapons, the seven powers and their weave arts (2026-12-03, coordinator relay 20:17Z).
# Strings and arts: systems/Combat_weapons_and_weave_v1_OPTION.md. Weapons: data/items/items.json (family, material, conducts, burns).
# World effects: systems/World_chemistry_v1_OPTION.md. Writes scripts/encounters/combat_codex_v1.json and
# story/Move_list_and_combat_codex_v1_OPTION.md. Flavour is DRAFT for Luna.
import json, os, re, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import BAD
HERE=os.path.dirname(os.path.abspath(__file__)); ROOT=os.path.dirname(HERE)
X=BAD+[re.compile(p,re.I) for p in [r"\bfavou?r\b",r"\bcolor\b",r"\bposture\b",r"\b(temperance|chastity|diligence|kindness|charity|humility|patience)\b",r"\b\w+, \w+,? and \w+\b"]]
def lint(s,w):
    for b in X: assert not b.search(s),(w,s)
FAM={"slash":dict(label="Slash",string=["Rising cut","Return cut (120 deg arc)"],finisher="Cleave (170 deg, x1.6, shoves)",feel="Wide arcs. Good against crowds."),
 "pierce":dict(label="Pierce",string=["Thrust","Twin thrust (long reach)"],finisher="Driving lunge (x1.7, 2.2 m lunge)",feel="Reach and a closing lunge."),
 "jab":dict(label="Jab",string=["Jab","Jab","Jab (fast)"],finisher="Gut stab",feel="The fastest string. Double damage from behind."),
 "blunt":dict(label="Blunt",string=["Bash","Backhand"],finisher="Overhead (x1.9, breaks guards fastest)",feel="Slow, and the best at breaking a guard."),
 "unarmed":dict(label="Unarmed",string=["Punch","Cross"],finisher="Kick",feel="The fallback when the hands are empty.")}
W={"street_cleaver":"A butcher's blade the Ring's poor carry for everything. It has opened more crates than throats, and it is not fussy which.",
 "knights_sword":"Straight and plain, and always well kept. The knights of the Old Castle pass these down, and the blade remembers every owner's grip.",
 "lamplighters_hookblade":"The hook was for pulling lamp cages down. Somebody sharpened the outside edge, and the Lamplighters never asked who.",
 "solari_sunsabre":"A trade house's dress sabre with a working edge under the gilt. The Solari say it was made to be seen. It was also made to be used.",
 "clan_sickle_sword":"Bronze, curved like a new moon. Windborne riders cut grass and rope with it from the saddle, and other things when they must.",
 "guard_flechette":"The Guard's long needle-blade. It keeps a drunk at arm's length and a Pack Hunter at two.",
 "guard_pike":"Ash wood and an iron head. Old Guard drill says a line of these is a wall. Old Guard drill was written before the Beasts.",
 "thalor_boarding_spear":"Short enough for a ship's deck, barbed enough to keep what it catches. It smells of tar whatever you do.",
 "hunters_javelin":"Cheap and light, and meant to be thrown. Most hunters carry three and come home with one.",
 "shadow_needle":"A blade as thin as a reed. Nobody admits to making them, and everybody knows where to buy one.",
 "rondel_dagger":"A round guard and a square spike. It was made for finding the gap in armour, and it is very good at it.",
 "twin_stilettos":"A pair, one for each hand. The Undercroft says two quick answers beat one good one.",
 "knuckle_spikes":"Iron over the knuckles. For when the argument is close and short.",
 "iron_maul":"A Guard maul for doors that won't open. It opens most things.",
 "shock_baton":"A Veinworks rod with a crystal in the head. It keeps a little charge and gives it away at the worst moment for whoever is hit.",
 "veyra_ore_hammer":"Forged from Veyra ore, which rings when it is struck. The miners say the hammer hears the seam before they do.",
 "quarterstaff":"Six feet of seasoned wood. Pilgrims carry them up the temple road and down again, and the road is safer for it.",
 "masons_mallet":"A stone head on a short haft. Masons use it to set rebuilt stone, and it knows how to take it down again."}
items=json.load(open("/mnt/project-files/v9-data/data/items/items.json"))
items=items.get("items",items)
WEAP=[]
for it in items:
    if it.get("kind")!="weapon": continue
    f=it["family"]; t=W[it["id"]]; lint(t,it["id"])
    mat=[]
    if it.get("conducts"): mat.append("Metal: carries shock. A Volt weave runs down it, and so does a live pool.")
    if it.get("burns"): mat.append("Wood: catches if held in fire, and never carries shock.")
    if it.get("material")=="stone": mat.append("Stone head: carries no shock and never burns.")
    WEAP.append(dict(id=it["id"],name={"shadow_needle":"Dusk Needle"}.get(it["id"],it["name"]),family=FAM[f]["label"],string=FAM[f]["string"],finisher=FAM[f]["finisher"],feel=FAM[f]["feel"],material=mat,codex=t,built=bool(it.get("built"))))
assert len(WEAP)==18,len(WEAP)
PW=[
 ("pyre","Pyre","Heat","the Lamp Cellars","Flame arc","A 190 deg burning sweep. Every foe in the arc catches fire.",None,
  "Lights dry fuel, and the fire spreads. Burns rope through. Dries wet ground. Melts ice and snow. Steam where it meets water.",
  "The First King's first flame. It wants to burn everything, and it is the lesson of the cellars not to let it."),
 ("hoarfrost","Hoarfrost","Cold","the Ice Dungeon","Shatter slam","A frost burst all round you. Chilled foes crack, and their guard gives faster.",None,
  "Freezes water into ice you can walk on. Puts fires out. Makes metal brittle for a few breaths. Drains a charged crystal.",
  "Cold that keeps what it holds. The Ice Dungeon teaches it to the ones who keep their word."),
 ("volt","Volt","Shock","Stormheart","Lightning lunge","A 3.5 m lunge. The foe is left charged and stunned.",("Load","Cast while crouched. A quiet charge on the target, one stack light or three heavy, set off later by Shock or a sync strike."),
  "Fills a whole pool at once. Runs through metal into anything touching it. Fills crystals until they blow. Wakes dead machines.",
  "The storm in a wire. It rewards whoever finishes the long work."),
 ("aqua","Aqua","Wet","the Azure Shallows","Undertow","Soaks every foe it touches and mends you a little. It does no extra damage.",None,
  "Puts out fire and makes steam. Soaks ground so shock carries. Wet fuel will not catch.",
  "Water that remembers. It mends more than it harms, and the Shallows never let anyone forget it."),
 ("thrum","Thrum","Force (push) and sound","Ironroot Cathedral","Ringing blow","The heaviest guard breaker of all. It rattles the foe.",("Weld prop","Cast while crouched. A loose thing locks in place for ten seconds. A living foe is pinned, briefly."),
  "Pushes. Rings cracked rebuilt stone apart. Shatters ice and glass. Clears steam.",
  "The note under the trees. It gives what the room asks for, and the room rings back."),
 ("draw","Draw","Force (pull)","the Bottom of the Well","Reeling hook","Twice the reach. Drags the foe in and holds it in Draw's grip.",None,
  "Pulls loose props and foes toward you. Some platforms come too.",
  "The pull of the deep. The Listeners kept it for nine hundred years, and they lend it only to those who bow."),
 ("dawnlight","Dawnlight","Light","the First King's tomb","Dawn cut","Dazzles and reveals every foe in the arc. Mends you a little.",("Shroud","Cast while crouched. A pool of dark at the aim point, about 4 m across for six seconds, that hides whoever stands in it."),
  "Lights glyphs on ancient stone. Shows what hides. Careless flare: a full-charge Mend dims your own sight for a moment.",
  "The slow sun. The First King's last light, and the one he waited for."),
]
POW=[]
for k,n,stim,where,art,artdo,crouch,world,codex in PW:
    for s in (artdo,world,codex): lint(s,k)
    d=dict(id=k,name=n,stimulus=stim,learned=where,weave_art=dict(name=art,does=artdo),world=world,codex=codex)
    if crouch: lint(crouch[1],k); d["crouched_cast"]=dict(name=crouch[0],does=crouch[1])
    POW.append(d)
SHADOW=dict(id="shadow",name="Shadow",hidden=True,gate="power.shadow",note="Dawnlight's dark twin on the Shadow path. No weave art yet; its sheet is still an OPTION.")
RULES=["A string is a chain of swings. Swing again before the last one ends to keep it going; a pause starts it over. The last swing is the finisher.",
 "A parry lands right as the blow does. It wears the foe's guard down most of all.",
 "Every foe has a guard that clean hits wear down. When it breaks, the foe reels for a moment and takes more from your weapon.",
 "A finisher or a charged heavy on a reeling foe is a crushing blow. It hits hardest of all and ends the break.",
 "Weave: cast with the free hand while a string runs, and the next swing becomes that power's art. On the finisher, the art keeps the finisher's weight.",
 "Crouched casts: a single cast while crouched fires the power's second cast (Load, Weld prop, Shroud)."]
for r in RULES: lint(r,"rules")
out=dict(schemaVersion=1,draft=True,status="DRAFT, story thread (Claude) 2026-12-03",about="Move list and codex text for the 18 weapons, the seven powers and their weave arts and crouched casts.",rules=RULES,weapons=WEAP,powers=POW,shadow=SHADOW,unarmed=FAM["unarmed"])
json.dump(out,open(os.path.join(HERE,"encounters","combat_codex_v1.json"),"w"),indent=1,ensure_ascii=False)
L=["POSITION Move list and combat codex v1 (Claude): OPTION, paper only. Numbers come from the combat pass; flavour is Luna's to word.","",
 "# Move list and combat codex (DRAFT)","","Claude · 2026-12-03. Data: `scripts/encounters/combat_codex_v1.json`, made by `scripts/combat_codex.py`. The strings and arts come from `systems/Combat_weapons_and_weave_v1_OPTION.md`. The weapons come from `data/items/items.json`.","","## How fighting works (the codex's first page)",""]
L+=[f"- {r}" for r in RULES]
L+=["","## Weapon families","","| Family | String | Finisher | Feel |","|---|---|---|---|"]
for k,f in FAM.items(): L.append(f"| {f['label']} | {' > '.join(f['string'])} | {f['finisher']} | {f['feel']} |")
L+=["","## The 18 weapons","","| Weapon | Family | Material | Codex |","|---|---|---|---|"]
for w in WEAP: L.append(f"| {w['name']}{' (built)' if w['built'] else ''} | {w['family']} | {' '.join(w['material'])} | {w['codex']} |")
L+=["","## The seven powers","","| Power | Touches the world as | Weave art | Crouched cast | World | Codex |","|---|---|---|---|---|---|"]
for p in POW: L.append(f"| {p['name']} ({p['learned']}) | {p['stimulus']} | **{p['weave_art']['name']}**: {p['weave_art']['does']} | "+(f"**{p['crouched_cast']['name']}**: {p['crouched_cast']['does']}" if 'crouched_cast' in p else "none")+f" | {p['world']} | {p['codex']} |")
L+=["",f"Shadow: {SHADOW['note']}"]
open(os.path.join(ROOT,"story","Move_list_and_combat_codex_v1_OPTION.md"),"w").write("\n".join(L)+"\n")
print("weapons",len(WEAP),"powers",len(POW))
