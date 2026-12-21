# Usage: python3 gen_progress.py <out_dir> <vault Claude dir>. Rebuilds DRAFT skill trees, power growth and labyrinth data from the vault notes.
import json, os, re, sys
OUT, V = sys.argv[1], sys.argv[2]
def w(path,obj):
    p=os.path.join(OUT,path); os.makedirs(os.path.dirname(p),exist_ok=True)
    with open(p,'w') as f: json.dump(obj,f,indent=2,ensure_ascii=False); f.write('\n')
def H(src): return {"schemaVersion":1,"status":"DRAFT","source":src}
def sid(s): return re.sub(r'[^a-z0-9]+','_',s.lower().replace("'","")).strip('_')
def rd(p): return open(os.path.join(V,p)).read()
def cells(line): return [c.strip() for c in line.strip().strip('|').split('|')]
def section(txt,head,level="## "):
    i=txt.index(level+head); j=txt.find("\n"+level,i+len(level)); return txt[i:j if j>0 else None]

# ---------- skill trees ----------
pg=rd("systems/Progression_gear_law_v1_OPTION.md")
def skills(cell):
    out=[]
    for part in re.split(r',(?![^()]*\))',cell):
        part=part.strip()
        if not part: continue
        m=re.match(r'\*\*(.+?)\*\*:?\s*(.*)',part) or re.match(r'\*\*(.+?)\*\*\s*\((.*)\)',part)
        if m: name,desc=m.group(1),m.group(2).strip(' :')
        else:
            m=re.match(r'([^()]+?)\s*\((.*)\)$',part); name,desc=(m.group(1),m.group(2)) if m else (part,"")
        built="built" in desc.lower()
        d={"id":sid(name),"name":name.strip()}
        if desc and desc.lower()!="built": d["desc"]=desc
        if built: d["built"]=True
        out.append(d)
    return out
ATTR={"Precision":"precision","Agility":"agility","Might":"might","Stamina":"stamina","Attunement":"attunement","Willpower":"willpower"}
classes=[]
for line in section(pg,"Starting classes","### ").splitlines():
    c=cells(line)
    if len(c)<4 or not c[0].startswith("**"): continue
    m=re.match(r'\*\*(\w+)\*\* \(([^)]*)\)',c[0]); name=m.group(1); attrs=[ATTR[a.strip()] for a in m.group(2).split(",")]
    cap=re.match(r'\*\*(.+?)\*\*:?\s*(.*)',c[3])
    classes.append({"id":sid(name),"name":name,"mainAttributes":attrs,
      "rows":[{"row":1,"opens":"start","skills":skills(c[1])},
              {"row":2,"opens":{"row1Used":True,"attributePoints":5},"skills":skills(c[2])},
              {"row":3,"opens":{"mainAttributeTier":"III"},"skills":[{"id":sid(cap.group(1)),"name":cap.group(1),"desc":cap.group(2),"capstone":True}]}]})
callings=[]
for line in section(pg,"Callings","### ").splitlines():
    c=cells(line)
    if len(c)<4 or not c[0].startswith("**"): continue
    m=re.match(r'\*\*(\w+)\*\* \(([^)]*)\)',c[0]); cap=re.match(r'\*\*(.+?)\*\*:?\s*(.*)',c[3])
    callings.append({"id":sid(m.group(1)),"name":m.group(1),"faction":m.group(2),
      "rows":[{"row":1,"opens":{"standing":"trusted"},"skills":skills(c[1])},
              {"row":2,"opens":{"standing":"trusted","row1Used":True},"skills":skills(c[2])},
              {"row":3,"opens":{"standing":"sworn"},"skills":[{"id":sid(cap.group(1)),"name":cap.group(1),"desc":cap.group(2),"capstone":True}]}]})
w("data/progression/skill_trees.json",{**H("Claude/systems/Progression_gear_law_v1_OPTION.md"),
  "notes":"Skill names wait for Luna. Learned skills still level by use (built). Shared teacher skills are open to every class.",
  "shared":["guard_and_parry","loose_grip","tight_grip","dual_wield","wall_run","mantle","soft_fall"],
  "classes":classes,"callings":callings,
  "rules":{"clashes":[["warden","shade"]],"clashRule":"cannot both reach sworn",
    "matchingPairs":{"rogue":"shade","duelist":"warden","tinker":"reader","bruiser":"outrider"},"matchBonus":"one bonus skill in the calling's row 2",
    "cultIsNotACalling":True}})
w("data/progression/soul.json",{**H("Claude/systems/Progression_gear_law_v1_OPTION.md"),
  "attributes":["might","stamina","agility","precision","willpower","attunement","presence"],"attributeMax":100,
  "pointsPerLevel":1,"pointCostAbove75":2,"levelCap":99,"mainStoryEndLevel":[40,50],
  "grades":["Novice","Adept","Expert","Master","Greater","Apex","Legendary"],
  "skillLevelToGrade":{"1":"Novice","2":"Novice","3":"Adept","4":"Adept","5":"Expert","6":"Expert","7":"Master","8":"Greater","9":"Apex","10":"Legendary"},
  "xpSources":{"skillUse":True,"powerUse":True,"questOnce":True,"discovery":True,"workOrder":"small","kills":0},
  "deathKeepsXp":True,"respec":{"where":"lamp_shrine","perAct":1,"resets":"attributes_only"},
  "pacingGuess":[{"at":"prologue_end","level":3},{"at":"act1_end","level":10},{"at":"act2_end","level":20},{"at":"act3_end","level":32},{"at":"act5_end","level":45}],
  "rebirth":{"source":"[Oriid Direct - 16:38 - 12/02/2026]: at each New Game+ the player may be reborn: the soul keeps everything, only the body and appearance change; skills stack across runs",
    "keeps":["soulLevel","attributes","skills","powerAffinity","fieldGrammar","masteredVirtues","endingsSeen","codex","mapKnowledge"],
    "resets":["gear","money","property","companionTrust","standing","wanted","heartAndStands","questProgress","worldState"],
    "keepsake":"one carried item of the player's choice",
    "bodyChoice":"full appearance editor at rebirth; origin can change",
    "powersFromStart":"powers kept by the soul are usable from the Prologue in New Game+, at 60% output in the child body and full output after the years",
    "virtueTrialsPerVisit":"in New Game+ the player already holds the powers, so one visit to a labyrinth can clear both the King's Trial and the own step (virtue); the anti-virtue side is the other half of each labyrinth (story thread)",
    "soulLevelCapRaise":10,"note":"levelCap rises by 10 per ending seen (99 base)"},
  "totalPower":{"is":"field_grammar","source":"Oriid via coordinator, 12/02/2026: total power is Field Grammar, the existing meter",
    "meter":"Campaign.GrammarPct()","flagPrefix":"campaign.grammar.","fragments":10,"pctPerFragment":10,
    "bestEndingNeedsPct":100,"ascentNeedsPct":100,
    "note":"Separate from Soul Level and attributes. Soul Level is growth; Field Grammar is total power. Best ending and the Ascend road (major.33) need 100% (Campaign.EndingFor: 7 trials and 100%)."}})

# ---------- powers ----------
pd=rd("systems/Powers_depth_pass_v1_OPTION.md")
CODE={"Pyre":"Thermal","Hoarfrost":"Kinetic","Volt":"Electrostatic","Aqua":"Aqua","Thrum":"Resonant","Draw":"Gravitational","Dawnlight":"Luminous"}
LAB={"Pyre":1,"Hoarfrost":2,"Volt":3,"Aqua":4,"Thrum":5,"Draw":6,"Dawnlight":7}
powers=[]
for name,code in CODE.items():
    s=section(pd,name)
    def grab(lbl):
        m=re.search(r'\*\*'+lbl+r':\*\* ([^*]+?)\.\s',s); return m.group(1).strip() if m else None
    tiers={}
    for line in s.splitlines():
        c=cells(line)
        if len(c)==2 and c[0] in "2345" and c[0]: tiers[c[0]]=c[1]
    forks=re.findall(r'\*\*([^*]+)\*\* \(([^)]*)\)',tiers.get("3",""))
    ult=re.search(r'\*\*([^*]+)\*\* ultimate',tiers.get("5","")) or re.search(r'\*\*([^*]+)\*\*',tiers.get("5",""))
    twins={}
    for kind in ("light","heavy"):
        m=re.search(r'Twin-Cast '+kind+r', ([^:]+?)(?: \(([^)]*)\))?:\*\* ([^\n]+)',s)
        if m: twins[kind]={"name":m.group(1).strip(),"desc":m.group(3).strip()}
        else:
            t=re.search(r'^\| Twin-Cast '+kind+r' \| ([^|]+)\|',s,re.M)
            if t: twins[kind]={"name":None,"desc":t.group(1).strip()}
    emb=re.search(r'\*\*Embodiment rework(?:: ([^(.*]+?))?(?: \([^)]*\))?\.?\*\* ([^\n]+)',s)
    p={"id":name.lower(),"code":code,"name":name,"labyrinth":LAB[name],"job":grab("Job"),"mark":grab("Mark"),"syncStrike":grab("Sync strike"),
       "tiers":[{"tier":1,"adds":"base kit: four casts (SPL, SPH, DPL, DPH)"}]+[{"tier":int(k),"adds":v} for k,v in sorted(tiers.items())],
       "forks":[{"road":r,"id":sid(n),"name":n,"desc":d} for (n,d),r in zip(forks,["lantern","iron"])],
       "twinCast":twins,"ultimate":ult.group(1) if ult else tiers.get("5")}
    if emb: p["embodiment"]={"name":(emb.group(1) or "").strip() or None,"desc":emb.group(2).strip()}
    if name=="Draw": p["forks"]=[]; p["noFork"]=True
    powers.append(p)
w("data/powers/powers.json",{**H("Claude/systems/Powers_depth_pass_v1_OPTION.md"),
  "notes":"Tier text is design wording for the game thread, not player text. Forks: first is Lantern, second Iron; changeable at a crystal shrine for a fee. Draw does not fork.",
  "powers":powers})
w("data/powers/affinity.json",{**H("Powers_depth_pass_v1_OPTION.md (ladder) + built Affinity constants"),
  "notes":"Tiers 2 to 4 reuse the built AffinityRank1..3 thresholds (20, 60, 140). Tier 5 is new. Tier 1 = holding the power.",
  "tierThresholds":{"1":0,"2":20,"3":60,"4":140,"5":300},
  "gain":{"perCast":1,"perSync":3,"perCrown":20,"targetMult":{"air":0.25,"dummy":0.5,"enemy":1.0,"teacher":1.5},"hitWhileCastingMult":1.5},
  "perTier":{"syncBonus":0.2,"refund":2,"radius":0.5},
  "forkChange":{"where":"lamp_shrine","cost":100},
  "ascensionNeeds":{"tier":5}})

# ---------- labyrinths ----------
st=rd("story/Labyrinth_stories_v2_OPTION.md")
world={}
for line in section(st,"The seven").splitlines():
    c=cells(line)
    if len(c)==7 and c[0].isdigit():
        pw=c[1]; pocket=re.match(r'\*\*(.+?):\*\* (.*)',c[4])
        world[pw]={"creator":c[2],"virtue":c[3].lower(),"pocketWorld":pocket.group(1) if pocket else c[4],"pocketDesc":pocket.group(2) if pocket else "","feel":c[5],"gate":c[6]}
coach={}
for line in section(st,"How the labyrinths coach powers without babying").splitlines():
    c=cells(line)
    if len(c)==3 and c[0] in CODE: coach[c[0]]={"firstPass":c[1],"kingsTrial":c[2]}
OWN={}
for m in re.finditer(r'\*\*(\w+) \((\w+)\):\*\* ([^\n]+)',section(st,"Layer 2: the player's own step","### ")): OWN[m.group(1)]=m.group(3)
FILES=["story/Labyrinth_interiors_Pyre_Hoarfrost_v1_OPTION.md","story/Labyrinth_interiors_Volt_Aqua_v1_OPTION.md","story/Labyrinth_interiors_Thrum_Draw_Dawnlight_v1_OPTION.md"]
SCENE={"Pyre":"lab_pyre_cellars","Hoarfrost":"lab_hoarfrost_ice","Volt":"lab_volt_stormheart","Aqua":"lab_aqua_shallows","Thrum":"lab_thrum_ironroot","Draw":"lab_draw_warren","Dawnlight":"lab_dawnlight_tomb"}
PRE={"Pyre":"pyre","Hoarfrost":"hoar","Volt":"volt","Aqua":"aqua","Thrum":"thrum","Draw":"draw","Dawnlight":"dawn"}
UNLOCK={"Pyre":"story_act1","Hoarfrost":"story_act1_end","Volt":"map_after_second","Aqua":"map_after_second","Thrum":"map_after_second","Draw":"rabbit_folk_hidden","Dawnlight":"act5_tomb"}
# puzzle kit tags by keyword, so rooms can be checked against the shared kit
KIT=[("brazier|lamp","lamp"),("oil|fuel|root|burn","fuel"),("ice|freez|frozen|bridge","ice"),("pool|water|tide|flood|wave","water"),("pylon|switch|wire|circuit|charge","circuit"),
     ("statue","watcher"),("smoke","smoke"),("sludge","sludge"),("sound|ring|bell|hum|note","sound"),("gravity|fall|pull|stone","gravity"),("light|dark","light"),("door asks|give","offering")]
def kit(t): return sorted({k for pat,k in KIT if re.search(pat,t.lower())})
labs=[]
for fn in FILES:
    txt=rd(fn)
    for m in re.finditer(r'^## \d\. (\w+): (.+?) \((\w+)\)\n',txt,re.M):
        pw=m.group(1); body=txt[m.end():]; nxt=re.search(r'^## ',body,re.M); body=body[:nxt.start()] if nxt else body
        rooms=[]
        for line in body.splitlines():
            c=cells(line)
            if len(c)==4 and re.match(r'\d\. ',c[0]):
                rooms.append({"id":c[1].strip('`'),"order":int(c[0][0]),"name":c[0][3:],"puzzle":c[2],"teaches":c[3],"kit":kit(c[2]),"failure":"reset_room","virtueRoom":"virtue" in c[3].lower() or "choice" in c[3].lower()})
        foes=re.search(r'\*\*Foes in the Walk:\*\* ([^\n]+)',body)
        kp=re.search(r'### The Keeper: (.+?) \(`(\w+)`\)',body); ec=re.search(r'### The Echo \(`(\w+)`\)',body)
        tr=re.search(r"### The King's Trial \(`(\w+)`[^)]*\)\n\n([^\n]+)",body)
        lid=pw.lower(); p=PRE[pw]
        lab={"id":lid,"power":CODE[pw],"scene":SCENE[pw],"name":m.group(2),"virtue":m.group(3).lower(),"unlock":UNLOCK[pw],**{k:v for k,v in world.get(pw,{}).items() if k!="virtue"},
             "firstPass":{"rooms":rooms,"foes":foes.group(1) if foes else None,
                "echo":{"id":ec.group(1) if ec else f"{p}_echo","conversation":f"Claude/scripts/labyrinths/lab_{p}_echo.json","appearsAfter":{"tried":True,"orSeconds":60},"repeats":False},
                "keeper":{"boss":kp.group(2) if kp else None,"name":kp.group(1) if kp else None,"data":f"data/bosses/{kp.group(2)}.json" if kp else None},
                "coaches":coach.get(pw,{}).get("firstPass")},
             "secondPass":{
                "opensOn":"key.late" if pw!="Dawnlight" else "labyrinth.dawnlight.cleared (Act 5, before the gate)","door":f"Claude/scripts/labyrinths/lab_{p}_trial_door.json",
                "kingsTrial":{"id":tr.group(1) if tr else f"{p}_trial","goal":tr.group(2) if tr else None,"coaches":coach.get(pw,{}).get("kingsTrial"),"scored":True,
                   "entry":f"Claude/scripts/kings_trials/kt_{lid}_enter.json","passed":f"Claude/scripts/kings_trials/kt_{lid}_passed.json"},
                "ownStep":{"needsTier":5,"lockedLine":"the seal doesn't answer you yet","builtFrom":OWN.get(pw),
                   "door":f"Claude/scripts/kings_trials/ps_{lid}_door.json","templates":"Claude/scripts/labyrinths/personal_steps.json","opensAscensionFork":True,"coop":"host_save_only"}},
             "flags":{"walk":f"labyrinth.{lid}.walk","echo":f"labyrinth.{lid}.echo","keeper":f"labyrinth.{lid}.keeper","cleared":f"labyrinth.{lid}.cleared",
                      "trial":f"labyrinth.{lid}.trial","ownStep":f"labyrinth.{lid}.own_step"}}
        if pw=="Dawnlight": lab["secondPass"]["kingsTrial"]["quest"]="q_trial_dawnlight"
        labs.append(lab)
w("data/labyrinths/labyrinths.json",{**H("Claude/story/Labyrinth_interiors_*_v1_OPTION.md + Labyrinth_stories_v2_OPTION.md + Claude/systems/Labyrinth_puzzle_rules_v1_OPTION.md"),
  "rules":{"pocketWorldPerLabyrinth":True,"roomsPerWalk":6,"pattern":["gain","rule","test","mix","pressure","hold"],"failure":"reset_room_never_death","resetStones":True,
    "noHintsInside":True,"plaquesAreStoryOnly":True,"puzzleOutlines":"accessibility_off_by_default","leaveAndReturnKeepsState":True,
    "difficultyNeverChangesPuzzles":True,"moreThanOneAnswer":True},
  "endings":{"temp":{"firstPass":["pyre","hoarfrost","dawnlight"]},"good":{"firstPass":["pyre","hoarfrost","dawnlight"],"kingsTrialsAtLeast":2},
    "best":{"firstPass":7,"kingsTrials":7,"ownSteps":7,"ownStepsPending":"Oriid card from the story thread: 7 (flag audit, coordinator) or 2 (story notes, recommended there). Keep it one number.","rule":"Oriid 12/02: all seven labyrinths done on the first pass and the second pass"},"ascension":{"forksGivenUp":2,"fromOwnSteps":True},"evil":"as_good"},
  "labyrinths":labs})
print(len(classes),"classes",len(callings),"callings",len(powers),"powers",len(labs),"labyrinths",sum(len(l["firstPass"]["rooms"]) for l in labs),"rooms")
# Standing faction ids, one list for every gate (systems thread 12/02; council and veiled_flame named by the story thread's guarded places).
w("data/progression/factions.json",{"schemaVersion":1,"status":"DRAFT","source":"Claude/systems/Progression_gear_law_v1_OPTION.md; ids agreed with the story thread 12/02",
  "standingFlag":"ws.standing.<id>","words":["hated","wary","neutral","known","trusted","sworn"],
  "factions":[{"id":"guard","name":"King's Guard","calling":"warden"},{"id":"houses","name":"The Houses","calling":"factor"},{"id":"scholars","name":"Scholars","calling":"reader"},
   {"id":"syndicates","name":"Syndicates","calling":"shade"},{"id":"veiled_flame","name":"Veiled Flame","calling":"keeper"},{"id":"council","name":"The Council","calling":None},
   {"id":"windborne","name":"Windborne Clans","calling":"outrider"},{"id":"sea","name":"Reefborn and the sea groups","calling":"outrider"},{"id":"grove","name":"Grove Wardens","calling":"outrider"},{"id":"kin","name":"Verdant Kin","calling":"outrider"}],
  "notStanding":{"rabbit_folk":"read the private Heart (ws.heart.band), see data/home/property.json"},
  "skillFlag":"skill.<id> (for example skill.haggle, row 1 of the Factor calling)"})
