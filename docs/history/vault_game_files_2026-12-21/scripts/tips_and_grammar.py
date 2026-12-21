#!/usr/bin/env python3
"""Loading-screen tips (combat first, spoiler-safe, gated by act and by power) and the Field Grammar notebook that fills in
as the player discovers each element reaction and material. Coordinator relay 2026-12-03 22:09Z.
Notebook entries are keyed to the ids in scripts/text_v9/status.json ('world' = ElementWorld reactions, 'reactions' = the 18
power cross reactions as built). Material pages key to MaterialKind and the ground surfaces of ElementGrid.
Writes scripts/text/loading_tips.json, scripts/text/field_grammar_notebook.json, story/Loading_tips_and_Field_Grammar_v1_OPTION.md,
mirrors to project files. Replaces the ungated tip list in front_end.json (kept there until the build switches). DRAFT."""
import json, os, re, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import no_three
HERE=os.path.dirname(os.path.abspath(__file__)); ROOT=os.path.dirname(HERE); MIR="/mnt/project-files/v9-plan"
SPOIL=r"\b(Celestial|moons?|prison|Wade|Rabbit|vessel|seal stone|stair of seven|black seam|iron ring|tether line|window room|Ascension|The Watch|The Parting|Redemption|Iron Seal|Damnation|Unmaking|Final King|Shepherd|Almoner|the Reader|Chandler|Mender|Unknown|Shadow|Veiled Flame|Ramiris|regression|five fingers|hidden labyrinth|eighth)\b"
X=[re.compile(p,re.I) for p in [r"\bcombo\b",r",\s*not\s+\w+",r"\bnot\s+\w+,\s*but\b",r"\bfavou?r\b",r"\bcolor\b",r"lamp-bearer",r"\bposture\b",
   r"\b(temperance|chastity|diligence|kindness|charity|humility|patien\w*|virtues?)\b",r"\b(press|button|trigger|bumper|LB|RB|LT|RT|mouse|click)\b"]]+[
   re.compile(SPOIL),re.compile(r"\b[\w']+,\s+[\w']+,\s+(and\s+|or\s+)?[\w']+\b")]
def lint(s,w):
    for b in X: assert not b.search(s),(w,s,b.pattern)
    no_three(w,s); assert len(s)<=110,(w,len(s)); return s

# ---------------- loading tips ----------------
# act = minimum ws.act (1 opening to the Awakening, 2 after the Awakening, 3 the open board, 4 the late game).
# need = story flags that must all be set. Tips show only when their gate holds, so nothing names what the player hasn't met.
PW={"pyre":"power.pyre","frost":"power.hoarfrost","volt":"power.volt","aqua":"power.aqua","thrum":"power.thrum","draw":"power.draw","dawn":"power.dawnlight"}
TIPS=[]
def t(cat,text,act=1,need=None,weight=1):
    TIPS.append(dict(id=f"lt_{len(TIPS)+1:03d}",cat=cat,text=lint(text,f"tip {len(TIPS)+1}"),act=act,**({"need":need} if need else {}),**({"weight":weight} if weight!=1 else {})))
# combat (weighted up: the game is a fighting game)
t("combat","A string is a rhythm. Swing again before the last swing ends.",weight=2)
t("combat","Meet the blade right as it lands. Too early is waving. Too late is the floor.",weight=2)
t("combat","Clean hits wear a guard down. A parry wears it most.",weight=2)
t("combat","A reeling foe is open. End your string on them, or bring a heavy blow down.",weight=2)
t("combat","Watch the shoulder. The weapon only follows it.")
t("combat","A glint before a swing means you can guard it.",weight=2)
t("combat","A crimson ring and a diamond mean guarding won't save you. Parry the thrust. Dodge the sweep.",act=2,weight=2)
t("combat","A grab can't be parried. Step out of it, or get held.",act=2)
t("combat","Stop a string halfway and it starts over from the top.")
t("combat","Grip with both hands for heavier, slower blows. Hold the blow to charge it.",act=2)
t("combat","A weapon in each hand gives you two strings. Learn where they cross.",act=2)
t("combat","Parrying the air shrinks your window. Wait for the blow.",act=2)
t("combat","Two foes can swing at once. Keep a wall at your back.",act=2)
t("combat","Thralls never flee and never stop. Break their guard and end it.",act=2)
t("combat","Cracked rebuilt stone gives way to a heavy blow. Old grey stone never does.")
t("combat","The smith raises a blade's grade. A better grade holds an edge against wards.",act=2)
# weave arts, per power once the player has it
t("weave","Fire your power in the middle of a string and the next step becomes a weave art.",act=2,need=["power.pyre"],weight=2)
t("weave","Flame arc leaves the ground burning. Mind where you stand after.",act=2,need=["power.pyre"])
t("weave","Shatter slam chills everything round you. Frozen foes break under a heavy blow.",act=2,need=["power.hoarfrost"])
t("weave","Lightning lunge crosses the gap. The foe stays charged after.",act=2,need=["power.volt"])
t("weave","Undertow soaks what it touches and mends you a little.",act=2,need=["power.aqua"])
t("weave","Ringing blow breaks a guard faster than anything else you carry.",act=2,need=["power.thrum"])
t("weave","Reeling hook drags a foe into reach and holds it there.",act=2,need=["power.draw"])
t("weave","Dawn cut dazzles a foe and shows what hides.",act=2,need=["power.dawnlight"])
t("weave","Hold a power long enough and it floods your whole body. It costs more the longer it lasts.",act=2,need=["power.pyre"])
# the world answers (elements)
t("elements","Fire spreads through dry grass and stops at wet ground.",act=2,need=["power.pyre"],weight=2)
t("elements","Water puts fire out. The steam it makes hides you, and blinds you too.",act=2,need=["power.aqua"])
t("elements","Shock fills a whole pool. Anyone standing in it feels it, you included.",act=2,need=["power.volt"],weight=2)
t("elements","Metal carries shock to every metal thing touching it.",act=2,need=["power.volt"])
t("elements","In rain, open ground carries a spark much further.",act=2,need=["power.volt"])
t("elements","Ice never carries a shock. Stand on it when the floor is live.",act=2,need=["power.volt","power.hoarfrost"])
t("elements","Frost turns water into ice you can walk on. It won't last long.",act=2,need=["power.hoarfrost"])
t("elements","Cold metal turns brittle. Hit it hard and it shatters.",act=2,need=["power.hoarfrost"])
t("elements","Fire does nothing to iron or mud. Save it for grass and planks.",act=2,need=["power.pyre"])
t("elements","Clean water washes the Cult's sludge away for good. Fire only holds it back.",act=2,need=["power.aqua"])
t("elements","Every rule of the world works on you the same as on them.",act=2,need=["power.pyre"])
t("elements","Two powers cast together can meet. Try pairs you haven't tried.",act=2,need=["power.pyre","power.hoarfrost"])
t("elements","Dawnlight wakes marks on old grey stone that nothing else shows.",act=2,need=["power.dawnlight"])
t("elements","Your Field Grammar notebook writes down every reaction you see. Look for the blank pages.",act=2,need=["power.pyre"])
# foes and Keepers
t("foes","A ward turns aside one kind of power. Find the one that cracks it.",act=2)
t("foes","A ward that shrugs off one power may crack under another.",act=2)
t("foes","Wards that learn will be ready for the same blow a third time.",act=3)
t("foes","A blade can open any ward in the end. It just takes longer.",act=2)
t("foes","Hulks are deadly on any setting. Learn them, or go round.",act=2)
t("foes","Every labyrinth ends with a Keeper who knows its power better than you.",act=2,need=["labyrinth.pyre.cleared"])
t("foes","Keepers change how they fight as you wear them down. Watch for the turn.",act=2,need=["labyrinth.pyre.cleared"])
t("foes","Beasts hunt in packs. Break the one that leads and the rest falter.",act=2)
# co-op
t("coop","A friend can join from the couch at any quiet moment.",act=1)
t("coop","Two weave arts on one foe at the same moment make a tandem.",act=2,need=["power.pyre"])
t("coop","Stay beside a downed partner and hold to get them back up.",act=2)
# world and city (carried from front_end.json, spoiler-checked; three cut)
t("world","A bell turns every head in the street. Ring one you aren't standing next to.")
t("world","Thralls hear running. Walk past and they may never look.")
t("foes","Thralls were animals once. What moves them now is the Cult.",act=2)
t("foes","Black goo marks where a thrall fell. Where it pools, the Cult has been.",act=2)
t("foes","A Warden looks you over before it fights. Whatever it decides, it will not run.",act=2)
t("world","Shadows hide a child. Light shows one to everyone.",act=1)
t("world","You can save anywhere. The city won't hold it against you.")
t("world","A Guard who saw you will remember your face for a while. Out of sight, out of mind, eventually.")
t("world","Work-order boards pay in coin and in names. The Guard reads both.",act=2)
t("world","Locked doors have a pin that sticks. The rest are liars.")
t("world","Cooked food heals more than raw. Most things do.")
t("world","Every labyrinth teaches one power. The King's Trials teach you new ways to use the old ones.",act=3)
t("world","A stuck puzzle can wait. The labyrinth remembers where you left it.",act=2)
t("world","Companions fight better when you tell them where you want them.",act=2)
t("world","Overheard talk ends up in your journal as a lead. Listen to people.")
t("world","Carts leave the travel posts on the hour.",act=2)
t("world","Rest at a bed or a shrine to pass the night and save.")
t("world","Your choices change how people see you. Nobody tells you which way. You'll feel it.")
t("world","The city's Festival marks the night of the Equinox. Nobody has missed one in living memory.")
t("world","The edge storm has never let anyone through. Nobody is sure anyone has tried.",act=2)
t("world","Powers are rare. Most people who fight carry steel.")
t("world","The Windborne move camp at noon. Ask them why and they'll tell you noon said so.",act=2)
t("world","Wardens of the Whispering Groves can name every tree by its note.",act=2)
t("world","Every district of the city has its own bell. You'll learn them.")
t("world","Fragments of Field Grammar glow blue. Each one makes the notebook's margins clearer.",act=3)
CUT_FROM_FRONT_END={
 "There are two moons. Old folk won't look at the second one for long.":"Spoiler guard: the false moon. Art rule: nothing in the world says moon.",
 "The King's guard is two hands of five fingers. One hand you can see.":"Points at the Cult's five fingers before the player meets them.",
 "Field Grammar is the language the First King used to seal the dark. Its third page was left unfinished.":"Hints at the seal and the endgame. Replaced by the notebook tip.",
 "The Rabbit Folk keep to the mountains. They are older than the city, and they remember it.":"Spoiler guard: the Rabbit Folk.",
 "Your choices move your virtues. Nobody tells you which way. You'll feel it.":"Names the hidden meters. Reworded.",
 "The Council Hall runs the city. The Old Castle is where the King lives, they say.":"Out of date: Council Hall decision C (New Castle mid-city, Citadel alone on the west hill). Cut until the city text settles.",
 "Some blows you don't meet. Watch for the ones nobody could parry, and leave.":"Out of date: perilous thrusts can be parried now. Replaced by the crimson ring tip.",
 "Die outside the walls and you wake at your last save, with everything you learned.":"Kept out: how death outside the walls looks is still settling (flash, then white stone). Safe to restore once it's fixed.",
 "Priests' wards learn. Hit one the same way twice and it will be ready the third time.":"Reworded so it doesn't name the priests in act 2.",
 "Seven Kings, seven eras. This one is the Era of Greed.":"Kept out: era lore is on the deep-lore side and ties to the endings' sins.",
}
LOAD_LINES={"default":"The city is waking.","city":"The streets fill.","region":"The road goes on.","labyrinth":"The door remembers you.","ngplus":"Again.",
 "moon":"The air is still.","note":"Context lines from front_end.json. 'moon' was an ellipsis; any word works, but the key name stays internal."}

# ---------------- Field Grammar notebook ----------------
# chapter = the element the page is filed under. note = the player's own hand (short, observed, never the rule's numbers).
# hint = what a blank page shows before it's found (names the ingredients, never the result). find = when the build fills it.
CH=[("pyre","Pyre"),("hoarfrost","Hoarfrost"),("volt","Volt"),("aqua","Aqua"),("thrum","Thrum"),("draw","Draw"),("dawnlight","Dawnlight"),("materials","Ground and matter")]
WORLD={ # id: (chapter, note, hint, find)
 "wet_volt":("volt","Soaked, they light up like lanterns. Keep them wet, then strike.","Someone soaked to the skin, and a spark.","Electrify on a target that is wet"),
 "wet_hoarfrost":("hoarfrost","Wet skin takes the cold at once. Rain does half my work.","Something soaked, and cold.","Freeze on a target that is wet"),
 "burning_aqua":("aqua","Water on a burning man. The fire goes, the steam stays.","Someone on fire, and water.","Douse on a burning target"),
 "oil_pyre":("pyre","Pitch doesn't catch. It goes up, all of it, at once.","Spilled pitch, and a flame.","Ignite on a pitch-soaked target or cell"),
 "frozen_force":("thrum","Frozen things ring wrong. Hit them and they come apart.","Something frozen solid, and a heavy note.","Shatter on a frozen target"),
 "water_volt":("volt","The whole pool lit at once. Every one of them. Ice didn't carry it.","A pool of water, and a spark.","Electrify on a water cell (connected pool)"),
 "metal_volt":("volt","The rail carried it end to end. Mind what I'm touching.","Iron, and a spark.","Electrify through a metal cell or object"),
 "metal_hoarfrost":("hoarfrost","Cold iron snaps like old bread.","Iron, and cold.","Brittle on a metal cell or object"),
 "metal_pyre":("pyre","Fire on iron does nothing. Save the flame for something that burns.","Iron, and fire.","FIZZLE (new event): Pyre lands on a metal cell or object and nothing reacts"),
 "water_hoarfrost":("hoarfrost","A bridge where there was none. It won't stay.","Water, and cold.","Freeze on a water cell"),
 "ice_pyre":("pyre","Ice I made, and fire to unmake it. Back to water.","Ice, and fire.","Thaw on an ice cell"),
 "grass_pyre":("pyre","Dry grass ran with it. The wet strip next to it never caught.","Dry grass, and a spark of fire.","Ignite on a grass or brush cell (first spread)"),
 "mud_pyre":("pyre","Fire on mud just dies. Mud won't burn, so don't waste the flame.","Mud, and fire.","FIZZLE (new event): Pyre lands on a mud cell and nothing reacts"),
 "mud_hoarfrost":("hoarfrost","Frozen mud holds a boot like stone.","Mud, and cold.","Freeze on a mud cell"),
 "dirt_aqua":("aqua","Water on bare earth soaks away. The road stays a road.","Bare earth, and water.","FIZZLE (new event): Aqua lands on a bare earth cell and nothing reacts"),
 "sludge_aqua":("aqua","Clean water. The sludge goes and doesn't come back.","The Cult's sludge, and clean water.","Cleanse on a sludge cell"),
 "sludge_pyre":("pyre","Fire burns the sludge back. It creeps home after.","The Cult's sludge, and fire.","Ignite on a sludge cell"),
 "steam_hoarfrost":("hoarfrost","Cold in the steam and everyone inside comes out wet.","Steam, and cold.","Condense on a steam cell"),
 "crystal_volt":("volt","Crystal drinks the charge. Too much and it bursts, and its neighbours too.","Crystal, and a spark.","Overcharge or Electrify on a crystal"),
 "glyph_dawnlight":("dawnlight","Marks under the grey stone, only in the light.","Old grey stone, and light.","GlyphGlow"),
 "rain_volt":("volt","In rain, open ground carries a spark much further.","Rain, and a spark.","Electrify outdoors while raining"),
}
POWERR={ # 18 cross reactions: (chapter, note, hint)
 "frozen_chain":("volt","Frozen foes pass lightning along like a bucket line.","Frost and lightning, cast together."),
 "glitter_mist":("hoarfrost","Frost in the air catches the light. Nobody inside can see.","Frost and light, cast together."),
 "hail_well":("draw","Pull the hail into one place and let it fall.","Frost and pull, cast together."),
 "shatter_blast":("thrum","The note finds everything frozen and breaks it.","Frost and the ring, cast together."),
 "plasma_burst":("pyre","Fire and lightning don't share. They throw everything outward.","Fire and lightning, cast together."),
 "solar_flare":("dawnlight","Burning light. It blinds and it scorches.","Fire and light, cast together."),
 "firestorm":("draw","Pull a fire and it turns into a column.","Fire and pull, cast together."),
 "flame_wave":("thrum","The ring throws the fire forward like a wall.","Fire and the ring, cast together."),
 "storm_well":("draw","Pull them together and the lightning finds every one.","Lightning and pull, cast together."),
 "thunderclap":("thrum","Lightning and the ring together. My ears still hum.","Lightning and the ring, cast together."),
 "lightstep_pull":("dawnlight","Step through the light and drag one after me.","Light and pull, cast together."),
 "radiant_step":("dawnlight","Step through the light and land ringing.","Light and the ring, cast together."),
 "steam_veil":("aqua","Water on my own fire: a wall of steam to vanish in.","Fire and water, cast together."),
 "black_ice":("aqua","Freeze the water under them. They go down.","Frost and water, cast together."),
 "conductive_surge":("aqua","The water carries the shock to every one standing in it.","Lightning and water, cast together."),
 "prism_mist":("aqua","Light through the mist splits every way at once.","Light and water, cast together."),
 "maelstrom":("aqua","Spin the water and it drags them in.","Pull and water, cast together."),
 "breaker_wave":("aqua","The ring drives the water forward like a breaking sea.","The ring and water, cast together."),
}
MATERIALS={ # id: (name, note, unlock, entries filled from WORLD/POWERR by 'with')
 "mat_grass":("Dry grass and brush","Burns fast and far. Wet grass doesn't.","first grass_pyre, or first fire on grass",["grass_pyre"]),
 "mat_water":("Water","Puts fire out, carries a shock, freezes into a road.","first reaction on a water cell",["water_volt","water_hoarfrost","burning_aqua"]),
 "mat_ice":("Ice","Walkable for a while. Never carries a shock. Breaks under a heavy blow.","first ice formed",["ice_pyre","frozen_force"]),
 "mat_mud":("Mud and bare earth","Slows anyone in it. Fire dies on it. Cold locks it.","first mud made or stepped in",["dirt_aqua","mud_pyre","mud_hoarfrost"]),
 "mat_metal":("Metal","Carries a shock and turns brittle in the cold. Fire does nothing to it.","first reaction on metal",["metal_volt","metal_hoarfrost","metal_pyre"]),
 "mat_crystal":("Crystal","Stores a charge. Overfilled, it bursts.","first crystal charged",["crystal_volt"]),
 "mat_timber":("Timber","Catches and holds a fire. Breaks under a heavy blow.","first timber struck or burned",[]),
 "mat_stone":("Rebuilt stone","Cracked panels give way to a heavy blow or a ring.","first cracked panel broken",[]),
 "mat_old_stone":("Old grey stone","Never breaks. Holds marks that only light shows.","first strike on old grey stone",["glyph_dawnlight"]),
 "mat_sludge":("The Cult's sludge","Burns back for a while. Clean water ends it.","first sludge seen",["sludge_aqua","sludge_pyre"]),
 "mat_oil":("Oil","Goes up all at once.","first oil seen",["oil_pyre"]),
 "mat_steam":("Steam","Hides everyone inside, you too. Cold turns it back to water.","first steam made",["steam_hoarfrost","steam_veil"]),
 "mat_rain":("Rain","Soaks everyone. Open ground carries a spark further.","first rain",["rain_volt"]),
}
# Ten King's-margin lines, one per Field Grammar fragment (campaign.grammar.0..9, act 3). Old rules in an old hand. Spoiler-safe.
MARGINS=["What burns must be fed. Starve it and it bows.","Cold slows everything. Even time, if you let it.",
 "The spark goes where it is easiest. Make the easy way the one you want.","Water forgets its shape. Never its weight.",
 "Every stone has a note. Find it and the stone agrees.","What you pull also pulls on you.","Light shows. It doesn't choose what.",
 "Two rules meeting make a third. Write it down.","The ground keeps what you do to it. For a while.","Every rule here holds both ways. Mind which side you stand on."]
def notebook():
    st=json.load(open(os.path.join(ROOT,"scripts/text_v9/status.json")))
    assert set(WORLD)==set(st["world"]),set(WORLD)^set(st["world"]); assert set(POWERR)==set(st["reactions"]),set(POWERR)^set(st["reactions"])
    pages=[]
    for k,(ch,note,hint,find) in WORLD.items():
        w=st["world"][k]; pages.append(dict(id=k,kind="world",chapter=ch,title=w["result"],grammar=w["grammar"],note=lint(note,k),hint=lint(hint,k),find=find,**({"lesson":True,"needsEvent":"Fizzle"} if find.startswith("FIZZLE") else {})))
    for k,(ch,note,hint) in POWERR.items():
        r=st["reactions"][k]; pages.append(dict(id=k,kind="power",chapter=ch,title=r["name"],grammar=f"{r['a']} + {r['b']} → {r['name']}",note=lint(note,k),hint=lint(hint,k),
             find=f"the {r['a']} and {r['b']} cross reaction fires (PolarityCaster) with the player as either caster"))
    mats=[]
    for k,(nm,note,un,w) in MATERIALS.items():
        for e in w: assert e in WORLD or e in POWERR,(k,e)
        mats.append(dict(id=k,name=nm,note=lint(note,k),unlock=un,pages=w))
    margins=[]
    for i,m in enumerate(MARGINS):
        lint(m,f"margin {i}"); margins.append(dict(flag=f"campaign.grammar.{i}",chapter=CH[i%7][0] if i<7 else "materials",line=m))
    return pages,mats,margins
UI={"title":"Field Grammar","subtitle":"Notes in your own hand, and older notes in the margins.","count":"{found} of {total} pages",
 "blank":"Blank page","new":"New page: {title}","chapter_empty":"Nothing written here yet.","margin_label":"In the margin, in an older hand:",
 "first_open":"You start writing down what the world does. Every reaction you see gets a page.","filter_all":"All","filter_blank":"Blank pages"}
def main():
    pages,mats,margins=notebook()
    for k,v in UI.items(): lint(v,k)
    assert len({p["text"] for p in TIPS})==len(TIPS)
    TJ=dict(schemaVersion=1,draft=True,state="DRAFT, story thread (Claude) 2026-12-03",
      about="Loading-screen tips. Pick at random among tips whose gate holds: ws.act at least 'act', and every flag in 'need' set. 'weight' 2 shows twice as often (combat first). Never show the same tip twice in a row. Replaces front_end.json tips.",
      gates={"act":"ws.act: 1 the opening to the Awakening, 2 after the Awakening, 3 the open board, 4 the late game","power":"power.<name>, set when a labyrinth grants it"},
      tips=TIPS,loading=LOAD_LINES,cut_from_front_end=CUT_FROM_FRONT_END)
    NJ=dict(schemaVersion=1,draft=True,state="DRAFT, story thread (Claude) 2026-12-03",
      about="Field Grammar notebook. A page fills the first time its reaction happens near the player (the player caused it, or it touched them or a foe they were fighting). Page ids are the reaction ids in status.json: kind 'world' from ElementWorld, kind 'power' from the 18 cross reactions. Material pages fill on their unlock and list the pages filed under them. Pages carry into New Game+ (12/03); the fragments reset. Margins fill from the Field Grammar fragments (campaign.grammar.N) and don't change GrammarPct; the notebook count is separate and changes no ending. Save as story flags grammar.page.<id> and grammar.mat.<id>.",
      chapters=[dict(id=a,name=b) for a,b in CH],ui=UI,pages=pages,materials=mats,margins=margins)
    for d in [os.path.join(ROOT,"scripts/text"),MIR+"/scripts/text"]:
        os.makedirs(d,exist_ok=True)
        json.dump(TJ,open(os.path.join(d,"loading_tips.json"),"w"),indent=1,ensure_ascii=False)
        json.dump(NJ,open(os.path.join(d,"field_grammar_notebook.json"),"w"),indent=1,ensure_ascii=False)
    md(TJ,NJ); print("tips",len(TIPS),"pages",len(pages),"materials",len(mats),"margins",len(margins))
def md(TJ,NJ):
    from collections import Counter
    c=Counter((p["cat"],p["act"]) for p in TJ["tips"])
    L=["POSITION Loading tips and Field Grammar notebook v1 (Claude): OPTION, paper only. Combat-first loading tips gated by act and power, and a Field Grammar notebook that fills in as the player sees each element reaction and material, keyed to the reaction ids in status.json. Luna owns final wording.\n",
       "# Loading tips and the Field Grammar notebook v1 (DRAFT)\n",
       "Claude · 2026-12-03. Data: `Claude/scripts/text/loading_tips.json` and `Claude/scripts/text/field_grammar_notebook.json`, from `Claude/scripts/tips_and_grammar.py`. Reaction ids: `Claude/scripts/text_v9/status.json`.\n",
       "## Loading tips\n",
       f"{len(TJ['tips'])} tips. A tip shows only when its gate holds: `ws.act` at least its act, and its power flags set. So a tip never names a power, a Keeper or a place the player hasn't reached. Combat tips carry weight 2 and show twice as often.\n",
       "| Id | Kind | Act | Needs | Tip |","|---|---|---|---|---|"]
    for p in TJ["tips"]: L.append(f"| `{p['id']}` | {p['cat']}{' (x2)' if p.get('weight')==2 else ''} | {p['act']} | {', '.join('`'+n+'`' for n in p.get('need',[]))} | {p['text']} |")
    L+=["","### Cut or changed from the old tip list (front_end.json)\n","| Old tip | Why |","|---|---|"]+[f"| {k} | {v} |" for k,v in TJ["cut_from_front_end"].items()]
    L+=["","## Field Grammar notebook\n",
        "**What it is.** A notebook in the player's own hand. Every element reaction the player sees gets a page, filed under a power or under ground and matter. Blank pages show what they need (the ingredients) and never the result. The ten Field Grammar fragments of the open board add one old line each to the margins. The notebook count is separate from Field Grammar's percentage and changes no ending.\n",
        "**When a page fills.** The first time its reaction happens near the player: they caused it, or it touched them or a foe they were fighting. The build already raises `ElementWorld.Reacted` with an `ElementEventKind`; the **Fills when** column says which event and context. Power reactions fill when the cross reaction fires with the player as either caster (so a co-op partner's cast counts).\n",
        f"**Screens:** {NJ['ui']['title']}: *{NJ['ui']['subtitle']}* · counter \"{NJ['ui']['count']}\" · on a new page \"{NJ['ui']['new']}\" · first open: *{NJ['ui']['first_open']}*\n"]
    for cid,cname in CH:
        ps=[p for p in NJ["pages"] if p["chapter"]==cid]
        if not ps: continue
        L+=[f"### {cname}\n","| Id | Page | Rule | Note | Blank page | Fills when |","|---|---|---|---|---|---|"]
        for p in ps: L.append(f"| `{p['id']}` | {p['title']} | {p['grammar']} | {p['note']} | {p['hint']} | {p['find']} |")
        L.append("")
    L+=["### Ground and matter\n","| Id | Page | Note | Unlocks | Pages under it |","|---|---|---|---|---|"]
    for m in NJ["materials"]: L.append(f"| `{m['id']}` | {m['name']} | {m['note']} | {m['unlock']} | {', '.join('`'+x+'`' for x in m['pages'])} |")
    L+=["","### Margins (one per Field Grammar fragment)\n",f"Shown under \"{NJ['ui']['margin_label']}\"\n","| Fragment flag | Chapter | Line |","|---|---|---|"]
    for m in NJ["margins"]: L.append(f"| `{m['flag']}` | {m['chapter']} | {m['line']} |")
    L+=["","## For the game thread\n",
        "1. Tips: pick from `loading_tips.json` by gate and weight, and stop reading `front_end.json` tips.",
        "2. Notebook: on `ElementWorld.Reacted` and on each cross reaction, map the event to a page id (the Fills when column) and set `grammar.page.<id>` once. Toast: \"New page: {title}\".",
        "3. Material pages: set `grammar.mat.<id>` on their unlock.",
        "4. Margins read the existing `campaign.grammar.N` flags. No new save data.",
        "5. Rebirth: notebook pages carry into New Game+ (decided 12/03). The fragments (campaign.grammar.N) still reset. Rebirth.cs must keep grammar.page.* and grammar.mat.*.",
        "","## Friction\n",
        "- **Notebook pages are a new save list** (`grammar.page.*`). They're small (39 pages, 13 materials).",
        "- **Ten old tips are cut or changed**: four for spoilers (the second moon, the five fingers, the seal page, the Rabbit Folk), one for naming the hidden meters, and five for being out of date or on the deep-lore side."]
    t="\n".join(L)+"\n"
    for d in [os.path.join(ROOT,"story"),MIR+"/story"]:
        os.makedirs(d,exist_ok=True); open(os.path.join(d,"Loading_tips_and_Field_Grammar_v1_OPTION.md"),"w").write(t)
main()
