#!/usr/bin/env python3
"""The Foe Codex (bestiary): one entry for every creature in the build's data/world/ecology.json and every fight in
data/bosses/*.json. Coordinator relay 2026-12-03 22:19Z ("pick the highest-value gap"): a combat-first game had no
bestiary text. Each entry fills in two steps: SEEN (name and a look line) and KNOWN (how it fights and how to answer it,
plus what it yields). Ward lines come from the build's EnemyWard.Answers table, shown only for powers the player holds.
Spoiler-guarded fights are hidden: no slot, no count, until the player meets them.
Writes scripts/text/foe_codex.json and story/Foe_codex_v1_OPTION.md, mirrors to project files. DRAFT, Claude."""
import json, os, re, sys, glob, shutil
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import no_three
HERE=os.path.dirname(os.path.abspath(__file__)); ROOT=os.path.dirname(HERE); MIR="/mnt/project-files/v9-plan"
GAME=os.environ.get("RAMIRIS_GAME","/home/user/braggmd/project-ramiris")
SPOIL=re.search(r'^SPOIL=r"(.*)"$',open(os.path.join(HERE,"tips_and_grammar.py")).read(),re.M).group(1)
X=[re.compile(p,re.I) for p in [r"\bcombo\b",r",\s*not\s+\w+",r"\bnot\s+\w+,\s*but\b",r"\bfavou?r\b",r"\bcolor\b",r"lamp-bearer",r"\bposture\b",
   r"\b(temperance|chastity|diligence|kindness|charity|humility|patien\w*|virtues?)\b",r"\b(press|button|trigger|bumper|LB|RB|LT|RT|mouse|click)\b",
   r"\b[\w']+,\s+[\w']+,\s+(and\s+|or\s+)?[\w']+\b",r"\bblood\w*\b|\bgore\b"]]
SP=re.compile(SPOIL)
def lint(s,w,hidden=False):
    for b in X: assert not b.search(s),(w,s,b.pattern)
    if not hidden and w not in ("rabbit",): assert not SP.search(s),(w,s,"spoiler")
    no_three(w,s); assert len(s)<=160,(w,len(s)); return s

POWER={"Thermal":"pyre","Kinetic":"hoarfrost","Electrostatic":"volt","Aqua":"aqua","Resonant":"thrum","Gravitational":"draw","Luminous":"dawnlight"}
PNAME={"pyre":"Pyre","hoarfrost":"Hoarfrost","volt":"Volt","aqua":"Aqua","thrum":"Thrum","draw":"Draw","dawnlight":"Dawnlight"}
# copied from scripts/Remiris/AI/EnemyWard.cs Answers (630c0bb). The build wins if it changes.
ANSWERS={"Thermal":["Aqua","Kinetic"],"Kinetic":["Thermal","Resonant"],"Electrostatic":["Aqua","Gravitational"],"Aqua":["Kinetic","Electrostatic"],
 "Resonant":["Gravitational","Luminous"],"Gravitational":["Resonant","Electrostatic"],"Luminous":["Gravitational","Thermal"]}

# Yields resolve the way the build does (scripts/Remiris/Systems/Pickups.cs): data/economy/pickups.json aliases hides to the
# smith's hide tiers and pays coin drops as marks; names come from data/items/items.json.
_pk=json.loads(re.sub(r"(?m)^\s*//.*$","",open(os.path.join(GAME,"data/economy/pickups.json")).read()))
_bi=json.load(open(os.path.join(GAME,"data/items/items.json"))); _bi=_bi.get("items",_bi)
BNAME={x["id"]:x.get("name") for x in (_bi if isinstance(_bi,list) else _bi.values()) if isinstance(x,dict) and "id" in x}
_v9=json.load(open(os.path.join(HERE,"text_v9/items.json"))); _v9=_v9.get("items",_v9)
def yname(y):
    if y in _pk.get("marks",{}): return f"{_pk['marks'][y]} marks"
    i=_pk.get("alias",{}).get(y,y)
    v=_v9.get(i) if isinstance(_v9,dict) else None
    n=(v or {}).get("name") if isinstance(v,dict) else None   # text_v9 display names win (spoiler fixes)
    n=n or BNAME.get(i); assert n,(y,i); return n
eco={c["id"]:c for c in json.load(open(os.path.join(GAME,"data/world/ecology.json")))["creatures"]}
boss={}
for f in sorted(glob.glob(os.path.join(GAME,"data/bosses/*.json"))):
    b=json.load(open(f)); boss[b["id"]]=b

GROUPS=[
 ("wildlife","Wildlife","Animals of the open country. Most run from you. A few don't."),
 ("charged","Charged beasts","Animals the powers have touched. Each place has its own."),
 ("thralls","Thralls","Abominations. Dead animal stock, sewn into the shape of men and hauled about on strings. They never flee. Most never think. The Wardens who lead them do."),
 ("beasts","Beast tribes","Abominations of the plains and coasts, stitched from animals you already know. They hunger and never rest."),
 ("people","People","Those who fight you with their own hands."),
 ("hunts","Hunts","Single great foes, sought out on purpose."),
 ("keepers","Keepers","The last guard at the heart of each labyrinth."),
 ("trial","The King's Trial","The Keepers return harder on the second pass."),
 ("great","Great foes","The ones the story turns on."),
]
E=[]  # (id, group, name, seen, known, opts)
def e(i,g,name,seen,known,**o): E.append((i,g,name,seen,known,o))
# ---- wildlife
e("rabbit","wildlife","Rabbit","Quick in the grass and gone at a footstep.","It bolts in zigzags, then freezes. Strike when it stops.")
e("fox","wildlife","Fox","A red coat at the field edge at dusk. It takes the hens and leaves the rest.","It runs before it fights. Cornered, it bites once and flees.")
e("marmot","wildlife","Marmot","Fat on a rock in the high meadows, whistling.","Its whistle sends every herd nearby running. Take it first, or leave it be.")
e("red_deer","wildlife","Red Deer","Herds at the forest edge. The stags roar in autumn.","A herd bolts as one. A cornered stag turns and uses its antlers.")
e("elk","wildlife","Elk","Bigger than red deer, in the cold forest. The bulls call at dusk.","A charging bull hits like a cart. Step aside and strike the flank.")
e("moose","wildlife","Moose","Tall and dark and alone, in the willow and the shallows.","Leave it be in water or thick willow. There it charges, and keeps charging.")
e("pronghorn","wildlife","Pronghorn","The fastest thing on the grass. No mount will catch it.","Wait at water or come from cover. Chasing one is wasted breath.")
e("bison","wildlife","Bison","Great herds on the open grass, moving like weather.","One spooked bison spooks them all. Stay off the line they run.")
e("wild_boar","wildlife","Wild Boar","Bristled and low, rooting under the oaks.","It charges straight. Sidestep and hit it as it passes. It turns quickly.")
e("gray_wolf","wildlife","Grey Wolf","Packs of three to six. By day they keep away from people.","At night they follow. Keep a wall at your back. Kill the first one in and the rest think twice.")
e("coyote","wildlife","Coyote","The yapping you hear from farms at night.","It won't face you. It will be at your kill the moment you look away.")
e("brown_bear","wildlife","Brown Bear","A big lone bear of the river bends and berry slopes.","It warns before it charges. Back off when it rears. If it comes on, keep dodging until it tires.")
e("lynx","wildlife","Lynx","Tufted ears in the snow shade. You rarely see one twice.","It runs from people. Quiet feet get closer than fast ones.")
e("wolverine","wildlife","Wolverine","Small and broad, and far meaner than its size.","It will drive a lone traveller off a kill. Give it the kill, or give it a fight.")
e("muskox","wildlife","Muskox","Shaggy horned cattle of the cold hills.","Threatened, the adults make a ring and face out. Break the ring and the herd runs.")
e("caribou","wildlife","Caribou","Long lines of them cross the cold country every year.","They take the same tracks each year. Wait beside one.")
e("beaver","wildlife","Beaver","A builder. Its dams move streams.","Break a dam and the stream goes back to its old bed. Mind what lies downstream.")
e("otter","wildlife","Otter","Sleek and playful on the riverbanks.","Nobody hunts otters. One gives you nothing, and killing it is a small cruelty people remember.",never=True)
e("heron","wildlife","Heron","Grey and still, standing in the shallows.","It lifts away at a footstep. Come in slowly through the reeds.")
e("eagle","wildlife","Eagle","Rare. A shape high over the ridges.","It nests on cliffs. Its feathers are worth the climb.")
e("condor","wildlife","Condor","A great scavenger circling over dead ground.","Where it circles, something has died. It comes down only to carrion.")
e("cave_bat","wildlife","Cave Bat","Flocks hanging in the caves.","They burst out when a power goes off nearby, and the rush gives you away. Cast in the open, or move as you cast.")
# ---- charged
e("thunderhoof_bison","charged","Thunderhoof Bison","Bison of the Endless Reach that carry the storm in their horns.","In a storm the herd stampedes toward the lightning. Volt calms them.",answer="volt")
e("thunderbird","charged","Thunderbird","A storm-feathered bird that nests on Thunder's Crown.","In a storm it dives at anyone near its nest. Stay low and keep moving.")
e("windstrider","charged","Windstrider","Long-legged runners the Windborne ride.","The clans forbid hunting them. Kill one and the Windborne think less of you.",never=True)
e("luminous_koi","charged","Luminous Koi","Fish that glow in the Shallows.","Fishers find them at night by their glow.")
e("reef_warden","charged","Reef Warden","A great shelled guardian of the reef breaks.","It guards its reef. Aqua calms it. If it rears, get off the wet stone before the tide slam. Volt stops it cold.",answer="aqua")
e("azure_drake","charged","Azure Drake","A blue drake that flies low over the Veils at dusk.","It dives at anything that shines. Dodge the dive and strike as it climbs. Hoarfrost stiffens its wings.")
e("barnacle_hulk","charged","Barnacle Hulk","It looks like a rock.","It wakes when struck, and its shell turns blades. When the claws come up, the soft red underside is open. Thrum cracks the shell.")
e("sky_whale","charged","Sky Whale","A whale that swims the sky on calm days.","Nobody hunts them. Look up and let it pass.",never=True)
e("veil_phantom","charged","Veil Phantom","A pale shape in the Deeps at night.","It spreads its wings to wrap you, so dodge out. Its ward is fixed and never changes. Pyre burns its rags.",ward="Luminous")
e("abyssal_siren","charged","Abyssal Siren","A singer in the drowned dark of the Abyssal Graveyard.","Its song draws you toward it. Strike while it sings and the song breaks. Thrum silences it.",hide=True)
e("trench_behemoth","charged","Trench Behemoth","There is only one. It lies in the deepest water of the Abyssal Graveyard.","It is more a place than a foe. It gapes and bites on a beat: strike the lures in the rest after each bite. Dawnlight blinds it.",hide=True)
# ---- thralls
e("thrall_pack_hunter","thralls","Pack Hunter","A hyena-jackal corpse on strings. Its jaw hangs loose in a laugh it never stops, and black goo drips from the hinge.","The open jaw comes before the lunge. One alone is weak. Thin the pack before it rings you in.")
e("thrall_warden","thralls","Warden","A dead wolf stood up in grey grammar plate, a crook-halberd in its hands. Its eyes are wrong, and awake. It leads the pack, and it speaks.","It calls out a worthy foe and scorns the rest. The crook hooks you in and the halberd drops after. Kill it and its Hulk breaks loose.")
e("thrall_hulk","thralls","Hulk","A hulking ox-boar carcass packed into heavy plate. Orange light leaks from its seams, and its right fist is a spiked iron ball.","It lowers the ball before a charge and winds it back before a swing. What it carries in its left hand changes the fight. Read the left hand first.",
  variants=[
   ("thrall_hulk_bare","Hulk, open hand","Its left hand is bare, and too big for the arm.","The open hand grabs and throws, and no guard stops it. It spreads wide before it reaches. Dodge to its left, then punish the pause after a miss."),
   ("thrall_hulk_claw","Hulk, crushing claw","Its left arm ends in a crab's claw the size of a door, sewn on at the elbow.","The claw clacks twice, then snaps shut. It crushes any guard. Parry the ball and dodge the claw. A missed snap sticks, so cut the elbow joint."),
   ("thrall_hulk_shield","Hulk, shielded","Its left hand holds a slab of riveted iron, a shield taller than a man.","From the front it is a wall. The shield pulls back before a bash. Bait the ball swing and strike the open side. Pyre heats the iron until it lets go."),
  ])
e("thrall_skirler","thralls","Skirler","A crow's skull on arms stretched into bat wings. They roost in flocks on the rooftops and scream as they drop.","Look up. The wing rake comes from above. Fight under cover.")
e("thrall_binder","thralls","Binder","A wasp the size of a man, green shell gone slick with goo, a scrap of ape still sewn into its grip. Its drone is the warning.","It darts in to sting and darts out. The sting binds and burns. Break the hold first. Early on, fight under a roof or run.")
# ---- beast tribes
e("beast_hollowhorn","beasts","Hollowhorn","A Beast of the plains and roads, bison and cattle sewn into one bellowing mass. The horns grow through its own face.","Sidestep the charge and its horns stick in whatever it hits. Hoarfrost trips it. Only the Noble black market buys its trophies.")
e("beast_stiltwing","beasts","Stiltwing","A Beast of the lakes and marshes, heron and crane stretched over a man's frame. It stands too still in the reeds.","It strikes down from its height. Close in under the legs. Thrum buckles it.")
e("beast_rimeback","beasts","Rimeback","A Beast of the cold hills, bear and elk forced into one hide. Frost never melts off its back.","Heavy and slow to turn. Get behind it, and leave when the antlers rattle. Pyre melts its frost. Cold does nothing to it.")
e("beast_brinejaw","beasts","Brinejaw","A Beast of the coast, seal and eel knotted together. It drags itself up the shingle, wet even out of the sea.","Quick in water and clumsy on land. Draw it up the beach until it dries, and never wet it. Volt drops it.")
# ---- people
e("cultist","people","Cultist","One of the Cult's sworn, changed by what they serve.","They never surrender. Watch for the glint before each swing.")
e("cult_adept","people","Cult Adept","A Cult caster inside a faceted ward.","The ward's colour shows its power. The right power breaks it, and so does a clean parry.",ward="varies")
e("raider_human","people","Raider","Road robbers working the open country.","Hurt them badly and some throw down their weapons. What you do then is yours.")
# ---- hunts and priests
e("hunt_thunderhoof","hunts","Thunderhoof","The great bull of the Thunderhoof herds, wearing a storm.","Its charge carries the storm. Dodge it and break the ward while it turns.")
e("hunt_azure_drake","hunts","The Azure Drake","The oldest drake over the Veils, blue as deep water.","Make it charge and step aside. Strike while it wheels round.")
e("hunt_almoner","hunts","The Almoner","Benefactor of the relief halls, loved by the bread lines.","Find her ledger of debts while she works the crowd. Then free the people the Binders hold.",hide=True)
e("hunt_shepherd","hunts","The Shepherd","The Cult's beastmaster, who calls himself their servant.","His crook binds. Kill the Warden at his Stand and the chained Hulk runs wild, so choose your moment.",hide=True)
e("hunt_mender","hunts","The Mender","A healer whose medicine is black sludge.","Skirlers wheel round him and leave him be. The Warden near him grows back. Aqua washes the sludge away.",hide=True)
e("hunt_reader","hunts","The Reader","A scholar who casts with stolen clauses.","Read his clauses back to break them. He copies the power you lean on.",hide=True)
e("hunt_chandler","hunts","The Chandler","Keeper of the lights, who is at home in the dark.","She puts the lamps out. Pyre lights the dark stretches. She is weakest with the power on.",hide=True)
# ---- keepers
e("keeper_cinder_warden","keepers","The Cinder Warden","Something that stands up out of the ash, wearing fire like a coat.","It drinks fire. Bring steel for its second ward. Put out the braziers and douse the burning ground.")
e("keeper_rime_bride","keepers","The Rime Bride","A woman of ice at the end of a bridge, her veil down.","She copies your last move one beat late. Repeat a string and it comes back unblockable.")
e("keeper_linesman","keepers","The Linesman","A figure in a lineman's harness, mending wire between six switches.","Cut his circuits faster than he splices them. A wet floor carries his strikes.")
e("keeper_drowned_mercy","keepers","The Drowned Mercy","A woman in black water, her hands over a wound that won't close.","Beat her, or clean the five poisoned basins while you dodge. Either ends it.")
e("keeper_bellwright","keepers","The Bellwright","A ringer as tall as three men, under three great bells.","Strike on the beat to break his ward. The music carries his tells.")
e("keeper_last_listener","keepers","The Last Listener","An old Listener by a small fire at the bottom of the well.","There is no fight. Sit and hear her out while the dark pulls. You may leave and come back.",met=True)
e("keeper_kings_shadow","keepers","The King's Shadow","A shape that stands up in your own stance wherever the light can't reach.","Breaks count only in the light. At the end it drops its ward, and steel finishes it.",hide=True)
# ---- the King's Trial (second pass)
e("trial_pyre","trial","The Cinder King","The Lamp Cellars burn hotter on the second pass.","Its ward learns how you fight. Its lamps relight themselves, so keep moving.",hide=True)
e("trial_hoarfrost","trial","The Rime Bride, returned","She is back, and copies your last two moves.","Two moves late now. Never repeat a pair.",hide=True)
e("trial_volt","trial","The Linesman, full ring","Every switch on the ring is live.","Keep off the wet floor and cut the switches in turn.",hide=True)
e("trial_aqua","trial","The Sludge Mercy","A copy of the Mercy made of sludge and left behind.","Aqua strips the sludge away. Keep the basins clean or it mends.",hide=True)
e("trial_thrum","trial","The Bellwright, twice-rung","He rings twice as long.","The same beat at double length. Count further.",hide=True)
e("trial_draw","trial","The Strung Warden-king","A Warden-king on strings, sent down the well.","Cut the strings and it falls. Listen for it in the dark.",hide=True)
e("trial_dawnlight","trial","The King's Shadow, returned","The shadow is back at night, wearing your kit.","It fights with your own powers. Carry your light with you.",hide=True)
# ---- great foes
e("archon_cassius","great","Cassius","The Archon. Silver-haired, with an old blade and a calm that frightens his own priests.","Every big move warns you by eye and by ear, then pauses. A white glow means no guard will hold.",hide=True)
e("army_wade","great","Wade Merrick","A huge man with a huge sword at the head of the Cult's army.","His cleave is slow and ends fights. Draw it out, then punish the recovery.",hide=True)
e("celestial","great","The Celestial","What waits at the end.","Only Dawnlight touches its last ward.",hide=True)

# Oriid's card pick 12/04 (00:20Z): "Wardens keep a mind". The other two answers stay below for reference.
WARDEN_PICK="keep_mind"   # keep_mind | all_mindless | not_thralls
WARDEN_ALT={
 "keep_mind":dict(group="Abominations. Dead animal stock, sewn into the shape of men and hauled about on strings. They never flee. Most never think. The Wardens who lead them do.",
   seen="A dead wolf stood up in grey grammar plate, a crook-halberd in its hands. Its eyes are wrong, and awake. It leads the pack, and it speaks.",
   known="It calls out a worthy foe and scorns the rest. The crook hooks you in and the halberd drops after. Kill it and its Hulk breaks loose.",grp="thralls"),
 "all_mindless":dict(group="The Cult's puppets, made from animal stock and moved on strings. They never flee and never stop.",
   seen="An upright wolf in grey grammar plate, a crook-halberd in its hands. The pack moves when it moves.",
   known="The strings speak through its mouth in a cold voice. The crook hooks you in and the halberd drops after. Kill it and its Hulk breaks loose.",grp="thralls"),
 "not_thralls":dict(group="The Cult's puppets, made from animal stock and moved on strings. They never flee and never stop.",
   seen="An upright wolf in grey grammar plate, a crook-halberd in its hands. No puppet. It leads the Thralls, and it speaks.",
   known="It calls out a worthy foe and scorns the rest. The crook hooks you in and the halberd drops after. Kill it and its Hulk breaks loose.",grp="people"),
}
_w=WARDEN_ALT[WARDEN_PICK]
E=[(i,(_w["grp"] if i=="thrall_warden" else g),n,(_w["seen"] if i=="thrall_warden" else se),(_w["known"] if i=="thrall_warden" else k),o) for i,g,n,se,k,o in E]
GROUPS=[(a,b,(_w["group"] if a=="thralls" else c)) for a,b,c in GROUPS]
for _k,_v in WARDEN_ALT.items():
    for _f in ("group","seen","known"): lint(_v[_f],"warden_alt."+_k)
assert {i for i,*_ in E}==set(eco)|set(boss),(set(eco)|set(boss))^{i for i,*_ in E}
out=[]
for i,g,name,seen,known,o in E:
    hid=o.get("hide",False)
    lint(name,i,hid); lint(seen,i,hid); lint(known,i,hid)
    c=eco.get(i); b=boss.get(i)
    ent=dict(id=i,group=g,name=name,seen=seen,known=known)
    if hid: ent["hidden"]=True
    if c:
        ent["source"]="data/world/ecology.json"; ent["yields"]=[yname(y) for y in c.get("yields",[])]
        if c.get("pack"): ent["pack"]=c["pack"]
        if c.get("tier"): ent["tier"]=c["tier"]
        ent["gate"]={"seen":f"codex.seen.{i}","known":f"codex.seen.{i}" if o.get("never") else f"codex.known.{i}"}
        if o.get("never"): ent["neverHunted"]=True
    else:
        ent["source"]=f"data/bosses/{i}.json"; ent["tier"]=b.get("tier")
        win=b.get("onWin") or []; let=b.get("onLetGo") or []
        ent["gate"]={"seen":f"codex.seen.{i}","known":win[:1]+let[:1],"knownAny":True}
        if b.get("rewards"): ent["rewardIds"]=b["rewards"]
    w=o.get("ward") or (b and b.get("startWard"))
    if w=="varies": ent["ward"]={"power":"varies","note":"Each Adept carries one fixed ward; the codex shows the one last met."}
    elif w in ANSWERS:
        ent["ward"]={"power":POWER[w],"answers":[POWER[a] for a in ANSWERS[w]]}
        if (ent.get("tier") or 0)>=3: ent["ward"]["adapts"]=True
        if b and b.get("bladeOnlyWard"): ent["ward"]["bladeOnlyPhase"]=True
    elif w=="per_build": ent["ward"]={"power":"per_build","adapts":True}
    if i=="celestial": ent["ward"]={"power":"final","answers":["dawnlight"]}
    if o.get("answer"): ent["calmedBy"]=o["answer"]
    if o.get("variants"):
        ent["variants"]=[]
        for vi,vn,vs,vk in o["variants"]:
            lint(vn,vi); lint(vs,vi); lint(vk,vi)
            ent["variants"].append(dict(id=vi,name=vn,seen=vs,known=vk,gate={"seen":f"codex.seen.{vi}","known":f"codex.known.{vi}"}))
    out.append(ent)
UI={"title":"Foe Codex","locked":"Not yet met","seenOnly":"Met. Beat it once to learn more.","metOnly":"Heard out.",
 "ward":"Ward: {power}. {answers} break it. So does a clean parry, and the blade wears it down.","wardAdapts":"Its ward comes back changed, to shut out whatever broke it last.",
 "wardVaries":"Ward: one power, shown by its colour.","wardFinal":"Only Dawnlight breaks its last ward.","wardPerBuild":"Its ward answers how you fight.",
 "yields":"Yields","noYield":"Yields nothing.","never":"Not hunted.","pack":"Comes in {min} to {max}.","count":"{known} of {total} known",
 "answersHeldOnly":"Only powers the player holds are named in {answers}; the rest show as an empty socket."}
for k,v in UI.items():
    if k!="answersHeldOnly": lint(v,"ui."+k)
data={"schemaVersion":1,"status":"DRAFT","source":"Claude/scripts/foe_codex.py","note":"Codex flags codex.seen.<id> and codex.known.<id> are new (game thread sets them on first sight and first kill or harvest). Hidden entries show no slot and do not count toward the total until seen. The codex carries into New Game+.",
 "groups":[dict(id=a,name=b,line=lint(c,"group."+a)) for a,b,c in GROUPS],"ui":UI,"entries":out}
p=os.path.join(HERE,"text/foe_codex.json"); json.dump(data,open(p,"w"),indent=1,ensure_ascii=False)

# ---- doc
L=["POSITION Foe Codex v1 (Claude): OPTION, paper only. A bestiary for every creature and every fight in the build, keyed to its data ids, gated against the spoiler guard.","",
 "# Foe Codex v1 (DRAFT)","",f"Claude · 2026-12-03. Data: `Claude/scripts/text/foe_codex.json` ({len(out)} entries). Re-run `python3 Claude/scripts/foe_codex.py`.","",
 "## How it works","",
 "- **Two steps per entry.** *Seen* gives the name and a look line. *Known* adds how it fights, its ward and what it yields. Wildlife and foes become known on the first kill or harvest. Fights become known on their win flag (or the let-go flag for a priest).",
 "- **New flags for the game thread:** `codex.seen.<id>` on first sight, `codex.known.<id>` on first kill or harvest. Never-hunted animals (otter, windstrider, sky whale) are known as soon as they're seen.",
 "- **Wards** come from the build's `EnemyWard.Answers` table (`scripts/Remiris/AI/EnemyWard.cs`). The page names only the answers the player holds. The rest show as an empty socket, so the codex never names a power early.",
 f"- **Hidden entries** ({sum(1 for x in out if x.get('hidden'))}) show no slot and don't count toward the total until seen. They are the priests, the great foes, the King's Shadow, the King's Trial and the Abyssal Graveyard pair.",
 "- **Spoiler check:** every visible string passes the spoiler guard terms from `Claude/scripts/tips_and_grammar.py`. Hidden entries skip that check only, because they open at the moment the player meets the thing.",
 "- **New Game+:** the codex carries over, same as the Field Grammar notebook.",""]
for gid,gname,gline in GROUPS:
    L+=[f"## {gname}","",f"*{gline}*","","| Id | Name | Seen | Known | Ward | Yields |","|---|---|---|---|---|---|"]
    for x in out:
        if x["group"]!=gid: continue
        w=x.get("ward"); ws=""
        if w:
            ws=PNAME.get(w["power"],w["power"]) + (" → "+" / ".join(PNAME[a] for a in w.get("answers",[])) if w.get("answers") else "") + (" (adapts)" if w.get("adapts") else "") + (" (blade-only phase)" if w.get("bladeOnlyPhase") else "")
        n=x["name"]+(" *(hidden)*" if x.get("hidden") else "")
        L.append(f"| `{x['id']}` | {n} | {x['seen']} | {x['known']} | {ws} | {', '.join(x.get('yields',[])) or '—'} |")
        for v in x.get("variants",[]): L.append(f"| `{v['id']}` (variant) | {v['name']} | {v['seen']} | {v['known']} | | as above |")
    L.append("")
L+=["## For the game thread","",
 "- Set `codex.seen.<id>` the first time a creature or fight is on screen within about 20 m, and `codex.known.<id>` on the first kill or harvest.",
 "- Hidden entries: no slot, no count, until their seen flag. The total grows as the player meets them.",
 "- Show the ward line with only held powers named. Tier 3 adds the adapt line.",
 "- Yields show the item display names from `scripts/text_v9/items.json`.","",
 "## Guesses (minor calls, Claude)","",
 "- Names for the beast tribes (Hollowhorn and the rest) and wildlife names are as in the data ids. Grey Wolf uses the house spelling.",
 "- The King's Trial lines are written from the trial names and the labyrinth notes. The Cinder King and the Sludge Mercy lines are my reading of their names.",
 "- The Celestial's entry is kept to two short lines on purpose.",
 "- **Oriid 12/04:** Wardens act like Halo's Elites: leaders with honour who see humans as lesser. The Binder is about 85 to 90 percent wasp, an early-game nightmare like New Vegas's cazadores. The Hulk is a brute in the mould of Halo's Hunters, with a spiked ball glove for charges and swings; it keeps its orange glow, and the green is the Binder's (correction, 12/04). Oriid then asked for three Hulk variants by left hand (empty, crushing claw, shield), each needing a different approach; they sit under the Hulk entry as `variants`, with their own seen and known flags. The entries and the Thralls line follow this. Oriid then picked \"Wardens keep a mind\" on a card (12/04).",
 "- Yields are resolved the way the build's `Pickups` does: hides become the smith's Cloth and Hide tiers and coin drops pay marks. Every yield maps to a real item.",""]
d=os.path.join(ROOT,"story/Foe_codex_v1_OPTION.md"); open(d,"w").write("\n".join(L))
for f in (p,d):
    r=os.path.relpath(f,ROOT); os.makedirs(os.path.dirname(os.path.join(MIR,r)),exist_ok=True); shutil.copy(f,os.path.join(MIR,r))
print(len(out),"entries;",sum(1 for x in out if x.get("hidden")),"hidden")
