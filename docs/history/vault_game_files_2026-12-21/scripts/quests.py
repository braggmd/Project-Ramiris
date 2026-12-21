# Builds data/quests/*.json, quest_flags.json and the campaign-bot routes from the story notes and the dialogue files.
# Schema: Claude/scripts/QUESTS.md (agreed with the systems and game threads, 12/02). Run: python3 quests.py
import json, re, os, glob, collections
ROOT="/home/user/oriid-s-obsidian-library/Claude"; ST=ROOT+"/story/"; SC=ROOT+"/scripts/"
OUTS=[SC+"quests", "/mnt/project-files/v9-plan/scripts/quests"]
ROUTES=[SC+"routes", "/mnt/project-files/v9-plan/scripts/routes"]
def load(f):
    s=open(f).read(); s=re.sub(r"^\s*//.*$","",s,flags=re.M); return json.loads(s)
def rows(text):
    out=[]
    for l in text.split("\n"):
        if l.startswith("|") and not re.match(r"^\|\s*-",l):
            out.append([c.strip() for c in l.strip().strip("|").split("|")])
    return out[1:] if out else []
def section(text, head):
    i=text.index(head); j=text.find("\n## ",i+len(head)); return text[i: j if j>0 else len(text)]
def clean(s): return re.sub(r"\*\*|`","",s).strip()
def first_sentences(s,n=2):
    s=clean(s); parts=re.split(r"(?<=[.!?])\s+",s); return " ".join(parts[:n])
# dialogue files: scene -> ids, and major choices per file
DLG={}; SCENE=collections.defaultdict(list); FILE_SCENE={}
for f in sorted(glob.glob(SC+"*/*.json")):
    if "/quests/" in f or "/routes/" in f or f.endswith(("personal_steps.json","lore_texts.json")): continue
    d=load(f)
    if "nodes" in d: DLG[d["id"]]=d
for pw in glob.glob(SC+"*/PLAY_WHEN.md"):
    for r in rows(open(pw).read()):
        if len(r)<2: continue
        fid=r[0].strip("`").replace(".json","")
        FILE_SCENE[fid]=r[1]
        for s in re.findall(r"sc_[a-z0-9_]+",r[1]): SCENE[s].append(fid)
def majors(ids):
    out=set()
    for i in ids:
        for n in DLG.get(i,{}).get("nodes",[]):
            for o in n.get("options",[]):
                if o.get("major_choice"): out.add(o["major_choice"])
    return sorted(out)
Q=[]
def quest(id,kind,title,acts,steps,talk=(),giver=None,heard=(),start=(),done_sets=(),reward="S",changed=None,where=None,comment="",bot=None,fail=()):
    talk=[t for t in talk if t in DLG]
    q={"id":id,"draft":True,"kind":kind,"title":title,"acts":acts}
    if where: q["where"]=where
    if giver: q["giver"]=giver
    q["heard"]=list(heard); q["start"]=list(start); q["talk"]=talk; q["steps"]=steps
    if fail: q["fail"]=list(fail)
    if changed: q["changed"]=changed
    q["done_sets"]=list(done_sets) or [f"quest.{id[2:]}.done"]
    q["reward"]={"xp":reward}
    m=majors(talk)
    if m: q["major_choice"]=m if len(m)>1 else m[0]
    q["bot"]=bot or {"main":"do","evil":"do"}
    Q.append((id,comment,q))
def step(sid,goal,done,hint=None):
    s={"id":sid,"goal":goal,"done":done}
    if hint: s["hint"]=hint
    return s
PRE_ACT1={"sc_1_01","sc_1_02","sc_1_03","sc_1_04","sc_1_05"}   # the Lockdown days and the years close the Prologue; Act 1 opens at the temple (canon.md, kept 12/03)
def act_of(sc):
    if sc in PRE_ACT1: return "prologue"
    m=re.match(r"sc_(p|e|\d)_",sc); a=m.group(1)
    return {"p":"prologue","e":"epilogue"}.get(a,a)
OLD={"cult.almoner_met":"ws.hunt.almoner.step=seed","cult.chandler_seen":"ws.hunt.chandler.step=seed"}
def flagtoks(w):
    out=[]
    for t in re.findall(r"`([^`]+)`",w):
        t=OLD.get(t,t)
        if "." in t and " " not in t and not t.startswith(("trials.","sc_")): out.append(t)
    return out
# ---------- main quests from the act breakdown ----------
LABSCENE={"sc_1_07":"pyre","sc_1_10":"hoarfrost","sc_2_03":"volt","sc_2_04":"aqua","sc_2_05":"thrum","sc_3_07":"draw","sc_5_01":"dawnlight"}
SPECIAL={"sc_3_08":"hunts","sc_4_09":"trials"}
ORDER=[]   # route order of quest ids (with markers)
bd=open(ST+"Act_scene_breakdown_v1_OPTION.md").read()
for r in rows(bd):
    if r and r[0].startswith("sc_e_") and len(r)==5: r=r[:4]+["",r[4],""]   # the Epilogue table has five columns (audit 12/03: its scenes had no quests)
    if not r or not r[0].startswith("sc_") or len(r)<7: continue
    sc,title,kind,place,band,summary,writes=r[:7]
    if sc in LABSCENE: ORDER.append(("lab",LABSCENE[sc])); continue
    if sc in SPECIAL: ORDER.append((SPECIAL[sc],None)); continue
    talk=SCENE.get(sc,[])
    sets=flagtoks(writes)
    done=[f"scene:{t}" for t in talk if t in DLG] or [f"quest.main_{sc}.done"]
    if sc=="sc_5_05": done=["ending.chosen"]
    if sc=="sc_1_01": done=["scene:a1_door_brin|scene:a1_door_pell|scene:a1_door_rook|scene:a1_door_tovik"]   # a player sees only their household's door talk
    if sc=="sc_1_04": done=["scene:a1_skip_brin|scene:a1_skip_pell|scene:a1_skip_rook|scene:a1_skip_tovik"]   # same: one household's skip talk
    if sc=="sc_p_02": done=["course.fest.crawl_gap|scene:pro_speech"]
    if sc=="sc_1_06": done=["scene:a1_awaken"]   # the temple opening (act1_temple.py) adds scenes around it; the Awakening alone closes the quest   # a calm festival with no task: it ends when the speech starts (course wiring 12/03)
    if sc=="sc_p_05": done=["scene:pro_hooded"]   # kf_fane_knife is optional on the course (Dais stone, off the route)
    if sc=="sc_p_06": sets=[s for s in sets if s!="fest.mercy.public"]   # the talk sets one of three flags; the quest must not set the public mercy on every path
    if sc=="sc_p_01": done=["scene:pro_origin_family|scene:pro_origin_orphan|scene:pro_origin_escaped"]   # one origin per run
    if sc=="sc_1_05": done=["scene:a1_job_brin_pay|scene:a1_job_pell_pay|scene:a1_job_rook_pay|scene:a1_job_tovik_pay|quest.main_sc_1_05.job_paid"]   # any household's first wage; warned and shrine are optional beats   # the ending is an act at a place (Claude/scripts/endings/ending_places.json)
    qid=f"q_main_{sc}"
    quest(qid,"main",clean(title),[act_of(sc)],[step("scene",first_sentences(summary,2),done)],talk=talk,done_sets=sets+[f"quest.main_{sc}.done"],reward="M",
          comment=f"{sc}, {clean(kind)}, {clean(place)}. From the Act scene breakdown.")
    ORDER.append(("q",qid))
# ---------- labyrinths: first pass, King's Trial, personal step ----------
LAB=[("pyre","The Lamp Cellars","1","verdant_crowns","pyre","Temperance"),("hoarfrost","The Ice Dungeon","1","ice_range","hoar","Chastity"),
     ("volt","Stormheart","2","endless_reach","volt","Diligence"),("aqua","The Azure Shallows","2","azure_shallows","aqua","Kindness"),
     ("thrum","Ironroot Cathedral","3","verdant_veil","thrum","Charity"),("draw","The Deep Warren","3","frostshatter_peaks","draw","Humility"),
     ("dawnlight","The First King's tomb","5","kings_tomb","dawn","Patience")]
for el,name,act,where,short,virtue in LAB:
    talk=[i for i in DLG if i.startswith(f"lab_{short}_") and "trial_door" not in i]
    if el=="hoarfrost": talk+=[i for i in DLG if i.startswith("hf_") or i=="bf_rime_bride_intro"]   # the room-by-room script (hoarfrost.py, 12/03)
    if el=="pyre": talk+=[i for i in DLG if i=="bf_cinder_warden_intro"]
    ROOMS={"volt":("sv_","bf_linesman_intro"),"aqua":("as_","bf_drowned_mercy_intro"),"thrum":("ic_","bf_bellwright_intro"),"draw":("dw_","bf_last_listener_intro"),"dawnlight":("ft_","bf_kings_shadow_intro")}   # room-by-room scripts for the open-world five (12/03); prefix and Keeper intro
    if el in ROOMS: talk+=[i for i in DLG if i.startswith(ROOMS[el][0]) or i==ROOMS[el][1]]
    keeper=("Sit with the Last Listener at the well." if el=="draw" else "Beat the Keeper.")   # leaving early is allowed and noticed (Keeper Fight Looks page, 12/03)
    quest(f"q_lab_{el}","labyrinth",name,(["2","3"] if el=="thrum" else [act]),[   # Thrum: Act 2 "if reached" in the breakdown, Act 3 in the old tag (pacing fix P11)
        step("walk",f"Walk the six rooms of {name}.",[f"labyrinth.{el}.walk"]),
        step("echo","Follow the Echo of the King who built it.",[f"labyrinth.{el}.echo"]),
        step("keeper",keeper,[f"labyrinth.{el}.keeper"])],
        talk=talk,heard=[f"labyrinth.{el}.known"],where=where,done_sets=[f"labyrinth.{el}.cleared",f"power.{el}"],reward="L",
        comment=f"First pass. Tests {virtue}. Interiors in Claude/story/Labyrinth_interiors_*.",
        bot={"main":"do","evil":"do" if el in ("pyre","hoarfrost","volt","aqua","dawnlight") else "skip"})
    quest(f"q_trial_{el}","labyrinth",f"King's Trial: {name}",["4","5"],[
        step("enter","Return to the labyrinth and hear the First King's charge.",[f"scene:kt_{el}_enter"]),
        step("trial","Pass the King's Trial.",[f"labyrinth.{el}.trial"])],
        talk=[f"lab_{short}_trial_door"]+([f"kt_{el}_changed"] if el!="dawnlight" else [])+[f"kt_{el}_enter",f"kt_{el}_passed"],heard=["campaign.late_key"]+(["trials.wave2"] if el in ("aqua","thrum","draw") else []),start=[f"labyrinth.{el}.cleared"],where=where,
        done_sets=[f"labyrinth.{el}.trial"],reward="L",comment="Second pass, layer 1 (Labyrinth stories v2)."+(" Wave 1 of the second pass (pacing fix P4)." if el in ("pyre","hoarfrost","volt") else " Wave 2: opens when a4_between_doors_a sets trials.wave2 (pacing fix P4)." if el in ("aqua","thrum","draw") else " Optional for the story, needed for the Best ending; never a gate on Cassius or the accounts (pacing fix P5)."),
        bot={"main":"do","evil":"do" if el in ("pyre","hoarfrost") else "skip"})
    quest(f"q_own_{el}","labyrinth",f"The second door: {name}",["4","5"],[
        step("door","Open the door shaped like you.",[f"scene:ps_{el}_door"]),
        step("own_step","Pass your own step, built from what you did.",[f"labyrinth.{el}.own_step"])],
        talk=[f"ps_{el}_door"],heard=[f"labyrinth.{el}.trial"],start=[f"tree.{el}.tier5"],where=where,
        done_sets=[f"labyrinth.{el}.own_step",f"ascension.fork.{el}"],reward="L",
        comment="Second pass, layer 2. Filled from the save by data/lore/personal_steps.json. Opens the element's Ascension fork.",
        bot={"main":"do","evil":"skip"})
# ---------- pointer quests get real steps or an honest note (pacing fix P10) ----------
for i,(qid,cm,q) in enumerate(Q):
    if qid=="q_main_sc_3_02":
        q["heard"]=["vault.key"]
        q["steps"]=[step("veil","Clear the Whispering Veil vault.",["vault.veil.cleared"]),step("sunscar","Clear the Sunscar Depths vault.",["vault.sunscar.cleared"]),step("mire","Clear the Abyssal Mire vault.",["vault.mire.cleared"])]
        Q[i]=(qid,cm+" The three vault flags are set in code when each vault's last room ends; the vaults give materials, conduit realizations and Grammar, no powers.",q)
    elif qid=="q_main_sc_3_11":
        Q[i]=(qid,cm+" Pointer quest: it has no scenes of its own. The content is the district lines (q_sq_*), the Vein Court and cadet debts. The game decides when it ends done (suggested: any four of them); no talk file belongs here.",q)
    elif qid=="q_main_sc_2_10":
        Q[i]=(qid,cm+" Pacing check (Acts 1 and 2): the lab has one fight, enc_mender_lab in scripts/encounters/pacing_encounters_v1.json, same on the Open and Closed routes.",q)
    elif qid=="q_main_sc_4_03":
        Q[i]=(qid,cm+" Pointer quest: the content is the priest hunts (q_hunt_*). On a kill-all route it has no scenes and completes at once; the game should not show it as an empty step.",q)
# ---------- spacers between the second-pass waves (pacing fix P4) ----------
TW1=["labyrinth.pyre.trial|labyrinth.hoarfrost.trial","labyrinth.hoarfrost.trial|labyrinth.volt.trial","labyrinth.pyre.trial|labyrinth.volt.trial"]   # any two of three
TW2=["labyrinth.aqua.trial|labyrinth.thrum.trial","labyrinth.thrum.trial|labyrinth.draw.trial","labyrinth.aqua.trial|labyrinth.draw.trial"]
quest("q_main_sc_4_09a","main","Between the doors: the bell",["4"],[step("scene","Tell the Bell-keeper what the first three doors held.",["scene:a4_between_doors_a"])],
      talk=SCENE.get("sc_4_09a",[]),start=TW1,done_sets=["trials.wave2","quest.main_sc_4_09a.done"],reward="S",
      comment="Spacer A (pacing fix P4). Plays after two of Pyre, Hoarfrost, Volt Trials; opens the Aqua, Thrum and Draw Trials.",bot={"main":"do","evil":"do"})
quest("q_main_sc_4_09b","main","Between the doors: the last one",["4"],[step("scene","Hear what waits under the old tomb.",["scene:a4_between_doors_b"])],
      talk=SCENE.get("sc_4_09b",[]),start=TW2,done_sets=["quest.main_sc_4_09b.done"],reward="S",
      comment="Spacer B (pacing fix P4). Plays after two of Aqua, Thrum, Draw Trials. No flags beyond done.",bot={"main":"do","evil":"skip"})
# ---------- priest hunts ----------
ph=open(ST+"Priest_hunts_v1_OPTION.md").read()
PRIEST=[("almoner","Ysolde Varn","a3_stand_varn"),("shepherd","Radomir Kessel","a3_stand_kessel"),("mender","Baltasar Ondrák","a3_stand_ondrak"),
        ("reader","Konstantin Ruhl","a3_stand_ruhl"),("chandler","Mathilde Saur","a3_stand_saur")]
for i,(pid,name,stand) in enumerate(PRIEST,1):
    sec=section(ph,f"## {i}. {name}")
    title=re.match(r"## \d\. (.*)",sec).group(1)
    st=[]; acts=[]
    for r in rows(sec):
        if len(r)<3 or r[0] in ("Step",): continue
        key=r[0].lower().replace(" ","_")
        st.append(step(key,first_sentences(r[2],2),[f"ws.hunt.{pid}.step={key}"] if key!="ending" else [f"campaign.priest.dead.{pid}|campaign.priest.spared.{pid}"]))
        acts+=re.findall(r"\d",r[1])
    quest(f"q_hunt_{pid}","priest_hunt",title,sorted(set(acts)),st,talk=[stand]+[i for i in DLG if i.startswith((f"bs_hunt_{pid}_",f"gf_{pid}_"))],   # fight barks and Stand beats (big_fights.py, 12/03)
         where=None,done_sets=[f"quest.hunt_{pid}.done"],reward="L",
          comment="Priest hunt. A step's check is the hunt value reaching it; the ending is either priest flag ('|' means either holds). The bot chases and kills on both routes.")
# ---------- district side quests ----------
DIST={"Lumen Ring":"lumen_ring","Citadel Spine":"citadel_spine","Crown Terraces":"crown_terraces","Inkward":"inkward","Warrenrow":"warrenrow","Dustveil":"dustveil","Veinworks":"veinworks"}
ds=open(ST+"District_side_quests_v1_OPTION.md").read()
for dname,did in DIST.items():
    sec=section(ds,"## "+dname)
    for r in rows(sec):
        if len(r)<4 or r[0]=="Quest": continue
        m=re.match(r"\*\*(.*?)\*\*\s*`(sq_[a-z_]+)`",r[0])
        if not m: continue
        title,sq=m.groups(); qk=r[1]; acts=sorted(set(re.findall(r"\d",r[2]))) or ["1"]
        story=clean(r[3]); sents=re.split(r"(?<=[.!?])\s+",story)
        steps=[step("take","Hear the giver out.",[f"scene:{sq}"]),step("do",sents[0],[f"quest.{sq}.do"])]
        if len(sents)>1: steps.append(step("finish"," ".join(sents[1:3]),[f"quest.{sq}.finish"]))
        changed=None
        if "Act 4" in r[2] or qk.lower().startswith("story-changed"):
            changed={"when":[f"ws.district.{did}.state>=locked_down"],"version":"act4"}
        quest(f"q_{sq}","district",title,acts,steps,talk=[sq],start=[f"scene:{sq}"],where=did,changed=changed,reward="S" if qk=="Small" else "M",
              comment=f"{dname} side quest ({qk}). The Act 4 version is the same quest file read with the district's state; the game thread can split it out.",
              bot={"main":"do","evil":"do" if majors([sq]) else "skip"})
# ---------- faction lines ----------
FAC=[("Faction_story_lines_v1_OPTION.md","### King's Guard","guard","fl_guard"),("Faction_story_lines_v1_OPTION.md","### Underground Syndicates","syndicates","fl_syndicate fl_tappers fl_double"),
     ("Faction_story_lines_v1_OPTION.md","### Great Houses","houses","fl_houses"),("Faction_story_lines_v1_OPTION.md","### Scholars of Inkward","scholars","fl_scholars"),
     ("Faction_story_lines_v1_OPTION.md","### The Veiled Flame","veiled_flame","fl_flame vf_"),
     ("Outsider_faction_lines_v1_OPTION.md","## Windborne Clans","windborne","fl_windborne"),("Outsider_faction_lines_v1_OPTION.md","## Grove Wardens","grove_wardens","fl_grove"),
     ("Outsider_faction_lines_v1_OPTION.md","## Verdant Kin","verdant_kin","fl_kin"),("Outsider_faction_lines_v1_OPTION.md","## The sea groups","sea_groups","fl_sea")]
for fname,head,fid,prefixes in FAC:
    t=open(ST+fname).read(); i=t.index(head); j=min([k for k in (t.find("\n### ",i+5),t.find("\n## ",i+5)) if k>0] or [len(t)])
    sec=t[i:j]; title=clean(head.lstrip("# "))
    st=[];acts=[]
    for r in rows(sec):
        if len(r)<3 or r[0]!=r[0].strip() or r[0] not in ("Door","Errand","Test","Oath","Turn"): continue
        key=r[0].lower(); st.append(step(key,first_sentences(re.sub(r"\[major\]","",r[2]),2),[f"quest.faction_{fid}.{key}"])); acts+=re.findall(r"\d",r[1])
    talk=[i for i in DLG if any(i.startswith(p) for p in prefixes.split())]
    quest(f"q_faction_{fid}","faction",title,sorted(set(acts)),st,talk=talk,reward="L",done_sets=[f"quest.faction_{fid}.done"],
          comment=f"Faction line from {fname}: Door, Errand, Test, Oath, Turn. Joining is tracked by the faction's Standing.",
          bot={"main":"do","evil":"do"})
# ---------- region questlines and the Rabbit Folk arc ----------
rg=open(ST+"Region_questlines_v1_OPTION.md").read()
REG={"crowns":"verdant_crowns","groves":"whispering_groves","ice":"ice_range","reach":"endless_reach","sea":"azure_shallows","veil":"verdant_veil","rf":"frostshatter_peaks","peaks":"frostshatter_peaks"}
for m in re.finditer(r"\n## \d\. ([^\n]+)",rg):
    head=m.group(1); sec=section(rg,"## "+m.group(0).strip()[3:])
    chain=re.search(r":\s*(the [^(]+)",head); title=(chain.group(1).strip().title().replace("The ","The ",1) if chain else head)
    m2=re.search(r"Acts? (\d)(?: to (\d))?",head); a0=int(m2.group(1)); a1=int(m2.group(2) or a0)
    acts=[str(a) for a in range(a0,a1+1)]
    if "Acts 1 to 5" in head: acts=["prologue"]+acts+["epilogue"]
    st=[]; rid=None; talk=[]
    for r in rows(sec):
        if len(r)<5 or not r[0].isdigit(): continue
        sid=r[1].strip("`"); rid=sid.split("_")[1]
        what=re.sub(r"\[major(, small)?\]\s*","",clean(r[-1])); st.append(step(sid.replace(f"rq_{rid}_","s"),first_sentences(what,2),[f"scene:{sid}"] if sid in DLG else [f"quest.{sid}.done"]))
        if sid in DLG: talk.append(sid)
    if not rid: continue
    if rid=="rf":
        talk+=["pro_hooded","a2_listening_well","rf_read_good","rf_read_neutral","rf_read_evil","rf_read_absolute_evil","a3_warrenkin","a3_warren_key"]
        st[0]["done"]=["scene:pro_hooded"]; st[2]["done"]=["scene:a2_listening_well"]; st[6]["done"]=["scene:a3_warrenkin|scene:rf_read_absolute_evil"]
    if st and st[0]["id"]=="s1" and f"rq_{rid}_1" in DLG: st[0]["done"]=[f"scene:rq_{rid}_1"]
    quest(f"q_region_{rid}","main" if rid=="rf" else "faction" if False else "district",title,acts,st,talk=talk,where=REG[rid],reward="L",
          comment=f"Region chain: {head}. Kind is district for the region chains (the nine kinds have no region kind; the systems thread may add one). The Rabbit Folk arc is main.",
          bot={"main":"do","evil":"do" if majors(talk) else "skip"})
    for lm in re.finditer(r"- `(rq_[a-z]+_[a-z]+)`: ([^\n]+)",sec):
        lid,txt=lm.groups()
        g=first_sentences(re.sub(r"\[major(, small)?\]\s*","",clean(txt)),2); g=g[:1].upper()+g[1:]
        quest(f"q_{lid}","district",lid.split("_",2)[2].title(),["3","4","5"] if rid=="rf" else acts,[step("do",g,[f"scene:{lid}"] if lid in DLG else [f"quest.{lid}.done"])],
              talk=[lid],where=REG[lid.split("_")[1]],reward="S",comment=f"Local quest in {head.split(':')[0]}.",
              bot={"main":"do","evil":"do" if lid in DLG and majors([lid]) else "skip"})
# ---------- region side-quest chains in full (region_chains.py talk + region_field.py field beats, 2026-12-03) ----------
RC={"obs":("The Observatory's Debt","verdant_crowns"),"shrine":("The Hill Shrine","verdant_crowns"),"appr":("The Warden's Apprentice","whispering_groves"),
    "dam":("The Dam Keepers","whispering_groves"),"ford":("The Ford That Burned","endless_reach"),"foal":("The Thunder Foal","endless_reach"),
    "mouth":("The River Mouth","azure_shallows"),"storm":("The Stormcaller's Ransom","azure_shallows"),"heal":("The Healer's Silence","verdant_veil"),
    "path":("The Path That Moved","verdant_veil"),"lake":("The Lake Under the Lake","ice_range"),"post":("The Snow Courier","ice_range")}
for cid,(title,where) in RC.items():
    tf=sorted(i for i in DLG if re.fullmatch(f"rc_{cid}_\\d",i)); fb=sorted(i for i in DLG if i.startswith(f"rg_{cid}_"))
    if not tf: continue
    st=[step(f"s{n}",FILE_SCENE.get(t,title)+f", step {n}.",[f"scene:{t}|scene:{t}_sold" if t+"_sold" in DLG else f"scene:{t}"]) for n,t in enumerate(tf,1)]
    tf=tf+sorted(i for i in DLG if i.startswith(f"rc_{cid}_") and i not in tf)
    quest(f"q_rc_{cid}","district",title,["2","3","4","5"],st,talk=tf+fb,where=where,reward="M",done_sets=[f"quest.rc_{cid}.done"],
          comment="Region side-quest chain: talk in region_chains/, field beats with an element or combat twist in region_field/ (Claude/story/Region_chains_full_v1_OPTION.md).",
          bot={"main":"do","evil":"do" if majors(tf) else "skip"})
tf=sorted(i for i in DLG if re.fullmatch(r"rf_road_\d",i))
if tf: quest("q_rc_road","district","The Unmarked Road",["3","4","5"],[step(f"s{n}",f"The Unmarked Road, step {n}.",[f"scene:{t}"]) for n,t in enumerate(tf,1)],
          talk=tf+sorted(i for i in DLG if i.startswith("rg_road_")),where="frostshatter_peaks",reward="M",done_sets=["quest.rc_road.done"],
          comment="Rabbit Folk chain: talk in region_chains/, the storm gap field beats in region_field/.",bot={"main":"do","evil":"skip"})
# ---------- Rabbit Folk access by Heart [Oriid Direct - 15:50 - 12/02/2026] ----------
RFW="frostshatter_peaks"
quest("q_rf_earn","district","A Door of Your Own",["3","4","5"],[
    step("task","Do one of the three things the Warren accepts: bring the dead home, keep the anchor stone sung, or be spoken for.",["rf.earn.carry|rf.earn.song|rf.earn.sponsor"]),
    step("done","Finish it.",["quest.rq_peaks_anchor.done|quest.rf_carry.done|scene:pro_hooded"])],
    talk=["rf_earn"],heard=["scene:rf_read_neutral"],where=RFW,reward="M",done_sets=["quest.rf_earn.done"],
    comment="Neutral heart only. Earns a door (rf_home_earned). Claude/story/Rabbit_Folk_access_v1_OPTION.md.",bot={"main":"skip","evil":"skip"})
quest("q_rf_home","district","The Warm Wall",["3","4","5","epilogue"],[
    step("offer","Hear the Warren's offer of a burrow.",["scene:rf_home_good|scene:rf_home_earned"]),
    step("take","Take the burrow.",["home.rabbit_folk_burrow.owned"])],
    talk=["rf_home_good","rf_home_earned","rf_home_lapsed"],heard=["quest.rq_rf_8.done"],start=["ws.heart.band=good|ws.heart.band=absolute_good|quest.rf_earn.done"],where=RFW,reward="S",
    done_sets=["quest.rf_home.done"],comment="Good heart: offered outright after rq_rf_8. Neutral: after q_rf_earn. Evil: never. Read live: a burrow locks while the band is evil (rf_home_lapsed).",
    bot={"main":"do","evil":"skip"})
quest("q_rf_smuggle","district","Nim's Run",["3","4","5"],[
    step("pay","Pay Nim to take you to the Draw gate by a forgotten run.",["rf.smuggler.paid"]),
    step("gate","Reach the burrow mouth of the Deep Warren.",["at:draw_gate"])],
    talk=["rf_smuggler"],heard=["ws.rf_state=refused"],where=RFW,reward="S",done_sets=["quest.rf_smuggle.done"],
    comment="Refused players, or anyone avoiding the Warren. Leads to q_rf_reckoning on the way out.",bot={"main":"skip","evil":"skip"})
quest("q_rf_sneak","district","Quiet Through the Warren",["3","4","5"],[
    step("runs","Cross the Warren's outer runs to the Draw gate unheard. Move under the storm's gusts; the Listeners hear heartbeats.",["at:draw_gate"])],
    talk=["rf_sneak_heard"],heard=["ws.rf_state=refused"],where=RFW,reward="S",done_sets=["quest.rf_sneak.done"],
    comment="If heard (rf.sneak.seen), the Warren turns hostile at the gate and waits at the mouth (q_rf_reckoning).",bot={"main":"skip","evil":"skip"})
quest("q_rf_reckoning","district","The Deep Rang",["3","4","5"],[
    step("face","Come out of the Deep Warren and face the Warren.",["scene:rf_reckoning"]),
    step("end","Serve the sentence, fight your way out, or run.",["ws.rf_state=sentenced|ws.rf_state=hostile|ws.rf_state=watched"])],
    talk=["rf_reckoning"],heard=["rf.sneak.seen|rf.smuggler.paid"],start=["labyrinth.draw.cleared"],where=RFW,reward="M",done_sets=["quest.rf_reckoning.done"],
    comment="Major choice row 42. A sentence (holding the tunnels in rq_rf_9 unpaid) can win the Warren back; a fight or a run leaves it hostile.",bot={"main":"skip","evil":"skip"})
# ---------- guarded places: honest, earned and back ways, with a reckoning (Claude/story/Guarded_places_v1_OPTION.md) ----------
GP=load(SC+"places/gates.json")["places"]
for g in GP:
    i=g["id"]
    quest(f"q_gate_{i}","faction",f"{g['name']}: the Way In",["2","3","4","5"],[
        step("ask","Ask at the way in.",[f"scene:gate_{i}_door"]),
        step("in","Be let in, by Standing or by doing what they ask.",[f"ws.gate.{i}=welcome|{g['earned']['flag']}"])],
        talk=[f"gate_{i}_door"],where=g["where"],reward="S",done_sets=[f"quest.gate_{i}.done"],
        comment=f"Honest and earned ways into {g['inside']}.",bot={"main":"do","evil":"skip"})
    quest(f"q_gate_{i}_back","faction",f"{g['name']}: the Back Way",["2","3","4","5"],[
        step("way","Get in another way: pay "+g["back"]["pay"]["who"]+" or slip past. Forcing it also works.",[f"gate.{i}.paid|gate.{i}.heard|gate.{i}.forced|at:{g['place']}"])],
        talk=[f"gate_{i}_pay",f"gate_{i}_heard"],heard=[f"ws.gate.{i}=refused"],where=g["where"],reward="S",done_sets=[f"quest.gate_{i}_back.done"],
        comment="A clean sneak costs nothing. Paid, heard or forced ways bring the reckoning.",bot={"main":"skip","evil":"do" if i=="vaults" else "skip"})
    quest(f"q_gate_{i}_reckoning","faction",f"{g['name']}: the Reckoning",["2","3","4","5"],[
        step("face","Face them on the way out.",[f"scene:gate_{i}_reckoning"])],
        talk=[f"gate_{i}_reckoning"],heard=[f"gate.{i}.paid|gate.{i}.heard|gate.{i}.forced"],where=g["where"],reward="S",done_sets=[f"quest.gate_{i}_reckoning.done"],
        comment=f"Major choice row {g['reckoning']['major_choice']}.",bot={"main":"skip","evil":"do" if i=="vaults" else "skip"})
# ---------- first hours after the Pyre slice (first_hours.py, 2026-12-03) ----------
quest("q_fh_work_board","work_order","The work board",["1"],[step("board","Sergeant Holm pins the first notice since the lockdown",["scene:fh_board_intro"]),
      step("paid","Finish any notice and collect the pay",["work.first_paid"],hint="Notices refresh at dawn")],
      talk=["fh_board_intro","fh_board_first_paid"],giver="Sergeant Holm",start=["quest.main_sc_1_08.done"],done_sets=["quest.fh_work_board.done"],reward="S",
      where="The Guard post by the Ring",comment="First hours: brings in the work boards (world_content_v1.json).")
quest("q_fh_collectors_book","district","The Collector's book",["1"],[step("book","Saiya has given you a blank collector's book. Start filling it.",["item.collectors_book"])],
      talk=["fh_saiya_book"],giver="Saiya",start=["quest.main_sc_1_11.done"],done_sets=["quest.fh_collectors_book.done"],reward="S",
      where="Saiya's cart",comment="First hours: opens the Collector's book and its Leads tab.")
quest("q_fh_saiya_joins","companion","Carry the light end",["2"],[step("join","Saiya wants to walk outside the wall with you.",["companion.saiya.joined"],hint="She waits at the outer gate")],
      talk=["fh_saiya_join"],giver="Saiya",start=["quest.main_sc_2_01.done"],done_sets=["quest.fh_saiya_joins.done"],reward="S",
      where="The outer gate",comment="First hours: Saiya joins as the first companion (minor call, story thread 12/03).",bot={"main":"do","evil":"do"})
# ---------- companion personal quests (quest structure thread 12/04, Companion_arcs_v2 pq_<id>_1..3) ----------
# Oriid 12/04: about 3 in 5 side and companion quests carry a fight. Saiya, Rhen and Lirael's quests get one
# (enc_pq_<id> in the game's data/encounters); Kaelin's and Wade's stay quiet on purpose. The last talk is the choice
# and sets companion.<id>.loyal. The quest pays the companion's trust (Systems/QuestRewards, companion kind).
PQ=[("saiya","q_comp_saiya_hummer","The Hummer",["3","4","5"],"Saiya","companion.saiya.recruited",
     [("find","Find the man who hummed, with Saiya.","pq_saiya_1"),("look","Let Saiya look at him.","pq_saiya_2")],"pq_saiya_3",True,"Saiya's camp talk 2 opens it"),
    ("rhen","q_comp_rhen_riders_road","The Riders' Road",["3","4","5"],"Rhen Windmane","companion.rhen.recruited",
     [("knot","Follow the rider's knot with Rhen.","pq_rhen_1"),("camp","Reach the riders' last camp at the Hem.","pq_rhen_2")],"pq_rhen_3",True,"Rhen's camp talk 3 opens it"),
    ("kaelin","q_comp_kaelin_mothers_day","Her Mother's Last Day",["3","4","5"],"Kaelin","companion.kaelin.recruited",
     [("shard","Read the Shard with Kaelin.","pq_kaelin_1"),("matron","Find out what the Matron hid.","pq_kaelin_2")],"pq_kaelin_3",False,"Kaelin's camp talk 4 opens it. Quiet on purpose"),
    ("lirael","q_comp_lirael_four","The Four I Can't Help",["3","4","5"],"Lirael","companion.lirael.recruited",
     [("notebook","Find the cure in the Mender's notebook.","pq_lirael_1"),("cache","Take the Mender's cache for Lirael.","pq_lirael_2")],"pq_lirael_3",True,"Lirael's camp talk 3 opens it"),
    ("wade","q_comp_wade_name_spared","The Name Spared",["4","5"],"Wade","companion.wade.oath",
     [("door","Walk with Wade to Katrina's door.","pq_wade_1"),("speak","Stand with him at the door.","pq_wade_2")],"pq_wade_3",False,"The Act 4 oath (Good branch) opens it. Quiet on purpose")]
for cid,qid,title,acts,giver,need,mid,last,fights,note in PQ:
    st=[step(sid,goal,[f"scene:{t}"]) for sid,goal,t in mid]
    if fights: st.append(step("fight","", [f"fight:enc_pq_{cid}"]))   # goal filled from the encounter index below
    st.append(step("choose",f"Decide it with {giver.split()[0]}.",[f"scene:{last}"]))
    quest(qid,"companion",title,acts,st,talk=[t for _,_,t in mid]+[last],giver=giver,start=[need,f"scene:{mid[0][2]}"],
          done_sets=[f"quest.{qid[2:]}.done"],reward="M",comment=f"Personal quest. {note}.")
# ---------- Hessa's reprisal (quest structure thread 12/04, game patch v9-quests 0003; Warden_rivals_v1 and enc_3_10) ----------
quest("q_faction_hessa_reprisal","faction","Hessa's reprisal",["3"],[step("taken","Hessa has taken them. She is waiting for you.",["fight:enc_3_10"])],
      heard=["fight:enc_3_08_almoner|fight:enc_3_08_chandler|fight:enc_3_08_mender|fight:enc_3_08_reader|fight:enc_3_08_shepherd"],
      done_sets=["quest.faction_hessa_reprisal.done"],reward="M",comment="Opens once any priest Stand is won. One step, done when enc_3_10 is won.")
Q[-1][2]["reward"]["marks"]="M"
# ---------- fight steps from the encounter index (quest structure thread 12/04) ----------
# Claude/code/quests/encounters_index.json is built by the quest thread's gen_encounters.py from the four fight passes.
# order "before": the fight goes before the quest's last step; "after": it becomes the last step.
EIX=ROOT+"/code/quests/encounters_index.json"
# Region-only side quests have no place QuestFights can stage at (game Systems/QuestFights.cs); list in project files
# v9-story/region_only_quest_fights_2026-12-04.txt. FIGHT_WHERE gives a fight step its own map place (game data/world/map.json).
REGION_ONLY=set()   # all placed by 12/04 (quests 0035-0036)
FIGHT_WHERE={"q_rc_obs":"rc_obs","q_rc_shrine":"rc_shrine","q_rc_ford":"rc_ford","q_rc_foal":"rc_foal","q_rc_road":"rc_road","q_rq_groves_blight":"gr_blight","q_faction_grove_wardens":"inkward","q_region_crowns":"cr_first_lamp","q_region_groves":"gr_wolf_track","q_region_ice":"ic_toll_house","q_faction_sea_groups":"az_sunken_vault","q_faction_verdant_kin":"vv_band_village","q_faction_windborne":"er_scattered_herd","q_rc_appr":"gr_pools","q_rc_dam":"rc_dam","q_rc_lake":"ic_under_lake","q_rc_post":"ic_courier_pass","q_region_reach":"er_wrecked_caravan","q_region_veil":"vv_kin_camp","q_rf_earn":"w_warren_falls","q_rq_crowns_kids":"cr_dome_path","q_rq_crowns_quarry":"rc_obs","q_rq_peaks_anchor":"fp_anchor_stone","q_rq_peaks_runner":"rc_road","q_rq_reach_birds":"er_lightning_tree","q_rq_reach_deserter":"w_hollin_farm"}
if os.path.exists(EIX):
    byq={id:q for id,_,q in Q}
    for e in json.load(open(EIX))["encounters"]:
        q=byq.get(e["quest"])
        if not q: continue
        have=[s for s in q["steps"] if f"fight:{e['id']}" in s["done"]]
        if have:
            for s in have:
                if not s["goal"]: s["goal"]=e["goal"]
            continue
        if e["quest"] in REGION_ONLY: continue   # no map place to stage the fight yet: the step would lock the quest (story thread 12/04)
        s=step("fight_"+e["id"][4:],e["goal"],[f"fight:{e['id']}"])
        if e["quest"] in FIGHT_WHERE: s["where"]=FIGHT_WHERE[e["quest"]]
        if e["order"]=="after" or len(q["steps"])<1: q["steps"].append(s)
        else: q["steps"].insert(len(q["steps"])-1,s)
# ---------- quest dialogue batches (story thread 12/04): work beats, turn-ins and Act 4 versions that set the step flags ----------
import glob as _g
for _f in sorted(_g.glob(os.path.join(SC,"quest_talk","index_batch*.json"))):
    _byq={id:q for id,_,q in Q}
    for _qid,_files in json.load(open(_f))["quests"].items():
        if _qid in _byq: _byq[_qid].setdefault("talk",[]); _byq[_qid]["talk"]+= [x for x in _files if x not in _byq[_qid]["talk"]]
    for _fac,_m in json.load(open(_f)).get("bridge",{}).items():
        _q=_byq.get("q_faction_"+_fac)
        if not _q: continue
        for _s in _q["steps"]:
            if _s["id"] in _m: _s["done"]=[f"quest.faction_{_fac}.{_s['id']}|{_m[_s['id']]}"]
# ---------- gate reckonings (quest thread 12/04): the talk comes first; the fight is the branch for running ("Run." sets
# ws.gate.<id>=hostile and the encounter stage starts the fight). Accepting the sentence or paying ends it without one. ----------
for _id,_,_q in Q:
    if not (_id.startswith("q_gate_") and _id.endswith("_reckoning")): continue
    _g=_id[len("q_gate_"):-len("_reckoning")]
    _f=[x for x in _q["steps"] if any(d.startswith("fight:") for d in x["done"])]
    _o=[x for x in _q["steps"] if x not in _f]
    for x in _f:
        x["done"]=[x["done"][0]+f"|ws.gate.{_g}=sentenced|ws.gate.{_g}=paid_off"]
        x["goal"]=x["goal"] or "Get out."
    _q["steps"]=_o+_f
# ---------- write quests ----------
for d in OUTS:
    if os.path.isdir(d):
        for f in glob.glob(d+"/*.json"): os.remove(f)
    os.makedirs(d,exist_ok=True)
ids=set()
for id,comment,q in Q:
    assert id not in ids,id; ids.add(id)
    body=json.dumps(q,indent=2,ensure_ascii=False); body="{\n  // [DRAFT - Claude] "+comment+"\n"+body[2:]
    for d in OUTS: open(f"{d}/{id}.json","w").write(body+"\n")
# ---------- flags ----------
F=collections.defaultdict(lambda:{"set_by":set(),"read_by":set()})
def addf(tok,role,who):
    for part in tok.split("|"):
        part=part.lstrip("!")
        if ":" in part: continue
        name=re.split(r"[=<>]",part)[0]
        F[name][role].add(who)
for id,_,q in Q:
    for c in q["heard"]+q["start"]+q.get("fail",[]): addf(c,"read_by",id)
    for s in q["steps"]:
        for c in s["done"]: addf(c,"read_by",id)
    for c in q["done_sets"]: addf(c,"set_by",id)
    if "changed" in q:
        for c in q["changed"]["when"]: addf(c,"read_by",id)
    addf(f"ws.quest.{id}","set_by","quest runner")
for did,d in DLG.items():
    for c in d.get("need",[]): addf(c,"read_by",did)      # file-level checks (echo files)
    for n in d["nodes"]:
        for o in n.get("options",[]):
            for c in o.get("need",[]) if isinstance(o.get("need"),list) else ([o["need"]] if o.get("need") else []): addf(c,"read_by",did)
            for c in o.get("set",[]): addf(c,"set_by",did)
CODE_SET=[("aqua_mercy_cleansed","fight code: all five basins cleaned (shallows/as_mercy_clean)"),("draw_listener_left_early","well code: the player stands during lab_draw_listener (deep_warren/dw_ll_left)")]   # flags the game sets outside talk (12/03)
for f,who in CODE_SET: addf(f,"set_by",who)
flags=[{"name":k,"type":"value" if k.startswith("ws.") else "flag","set_by":sorted(v["set_by"]),"read_by":sorted(v["read_by"])} for k,v in sorted(F.items())]
orphan=[f["name"] for f in flags if not f["set_by"] and not f["name"].startswith(("scene.","quest.","labyrinth.","campaign.","tree.","power.","ws.hunt.","ws.district.","companion.","ending.","heart.","aging.","household."))]
for d in [SC,"/mnt/project-files/v9-plan/scripts/"]:
    json.dump({"draft":True,"about":"Every flag and world value the quest files and Claude's dialogue files set or read, for the game thread to merge into data/story/flags.json. set_by and read_by list quest or dialogue ids. A flag read here and set by nobody is listed under unset.","flags":flags,"unset":orphan},open(d+"quest_flags.json","w"),indent=1,ensure_ascii=False)
# ---------- routes ----------
def picks(evil):
    out={}
    for did,d in DLG.items():
        for n in d["nodes"]:
            ops=n.get("options",[])
            if not any(o.get("major_choice") or o.get("heart") for o in ops): continue
            want=("evil","iron") if evil else ("good","lantern")
            cand=[o for o in ops if o.get("heart")==want[0]] or [o for o in ops if o.get("road")==want[1]] or ops
            out.setdefault(did,{})[n["id"]]=cand[0]["goto"]
    return out
def route_quests(kind):
    seq=[]
    for t,v in ORDER:
        if t=="q": seq.append(v)
        elif t=="lab": seq.append(f"q_lab_{v}")
        elif t=="hunts": seq+= [f"q_hunt_{p}" for p,_,_ in PRIEST]
        elif t=="trials":
            for e,*_ in LAB:
                if e=="dawnlight": continue
                seq+=[f"q_trial_{e}",f"q_own_{e}"]
                if e=="volt": seq.append("q_main_sc_4_09a")     # pairs, with a breath after each wave (pacing fix P4)
                if e=="draw": seq.append("q_main_sc_4_09b")
    # side content runs in its acts: put it before the first main quest of its first act
    byid={id:q for id,_,q in Q}
    side=[id for id,_,q in Q if q["kind"] in ("district","faction") or id.startswith("q_region_")]
    for sid in side:
        AO=["prologue","1","2","3","4","5","epilogue"]
        a=max(byid[sid]["acts"],key=AO.index) if byid[sid]["acts"] else "1"
        nxt=AO[AO.index(a)+1] if a!="epilogue" else None
        pos=next((i for i,x in enumerate(seq) if x.startswith("q_main_sc_") and act_of(x[7:])==nxt),len(seq)) if nxt else len(seq)
        seq.insert(pos,sid)
    if "q_trial_dawnlight" not in seq:
        i=seq.index("q_lab_dawnlight")+1; seq[i:i]=["q_trial_dawnlight","q_own_dawnlight"]
    return [s for s in seq if byid[s]["bot"][kind]=="do"]
R={
 "route_main":{"about":"Good heart, Lantern road. Every labyrinth with both sides: the King's Trial (virtue) and the Awakening step (anti-virtue) [Oriid Direct - 16:38 - 12/02/2026], every priest killed. Ascends at the stair: Ascension.",
   "evil":False,"kind":"main","expect":{"flags":["campaign.cassius.dead"]+[f"labyrinth.{e}.trial" for e,*_ in LAB]+[f"labyrinth.{e}.own_step" for e,*_ in LAB]+[f"campaign.priest.dead.{p}" for p,_,_ in PRIEST],"values":{"ws.ending":"best"},"not":["heart.evil_run"]}},
 "route_evil":{"about":"Evil heart, Iron road. The story labyrinths, Volt and Aqua, the tomb, and two King's Trials; Draw and Thrum skipped. Takes each priest's line at their Stand (the evil option). The Iron Seal at the moon gate.",
   "evil":True,"kind":"evil","expect":{"flags":["campaign.cassius.dead","heart.evil_run","labyrinth.pyre.trial","labyrinth.hoarfrost.trial"],"values":{"ws.ending":"iron_seal"},"not":["labyrinth.draw.cleared"]}}}
# The ending cycle (Claude/scripts/endings/ending_cycle.json): one route per ending. Derived from the two base routes by skipping quests and changing the act.
R["route_main"]["act"]={"place":"stair_of_seven"}; R["route_evil"]["act"]={"place":"iron_ring","group":"council"}
R["route_main"]["expect"]["values"]["ending.cycle"]="ascension"; R["route_evil"]["expect"]["values"]["ending.cycle"]="iron_seal"
NOBEST=("q_trial_","q_own_","q_lab_draw","q_main_sc_4_09")
def derive(base,about,act,cyc,ws,skip=(),flags=(),notf=(),extra=None):
    r=json.loads(json.dumps(R[base])); r["about"]=about; r["act"]=act; r["skip"]=list(skip)
    r["expect"]={"flags":[x for x in r["expect"]["flags"] if not x.startswith(tuple(f"labyrinth.{e}" for e,*_ in LAB)) or not skip]+list(flags),"values":{"ws.ending":ws,"ending.cycle":cyc},"not":list(notf)}
    if extra: r.update(extra)
    return r
R["route_saiya"]=derive("route_main","Good heart, every labyrinth on both passes, Saiya saved early and sworn. Gives her the First King's light at the stair: Saiya's Ascension.",{"place":"stair_of_seven","ascender":"saiya"},"saiyas_ascension","best",flags=["companion.saiya.oath","saiya.mastered"])
R["route_watch"]=derive("route_main","Good heart, no King's Trials or own steps and Draw skipped, so Best is not ready. Field Grammar from labyrinth and vault pages only. The player holds the seal stone: The Watch.",{"place":"seal_stone","vessel":"player"},"the_watch","good",skip=NOBEST,notf=["ending.best_ready","heart.evil_run"])
R["route_parting"]=derive("route_main","As the Watch, with Rhen sworn. Rhen kneels in the ring and the player steps out: The Parting.",{"place":"seal_stone","vessel":"rhen"},"the_parting","good",skip=NOBEST,flags=["companion.rhen.oath"],notf=["ending.best_ready","heart.evil_run"])
R["route_redemption"]=derive("route_evil","Evil heart, as the evil route. Unequips both hands and walks into the black seam: Redemption.",{"place":"black_seam","emptyHands":True},"redemption","redemption",flags=["heart.evil_run"])
R["route_damnation"]=derive("route_evil","Evil heart, as the evil route. Holds the anchor stone past the sixth district, fights tiers 2 and 3 on the stolen power, and dies: Damnation. The save ends.",{"place":"tether_line","holdPast":6},"damnation","damnation",flags=["heart.evil_run"])
R["route_unmaking"]=derive("route_main","Good heart with no King's Trials, no own steps and the vault pages skipped, so Field Grammar stays under 60. No place answers in the window room; the bot tries the stair once and waits: The Unmaking.",{"place":None,"tryOnce":"stair_of_seven","wait":120},"the_unmaking","unmaking",skip=NOBEST+("q_lab_thrum","q_lab_aqua","q_lab_volt"),notf=["ending.best_ready","heart.evil_run"])
R["route_final_king"]=derive("route_main","New Game+ on a profile with all seven endings seen (the bot seeds ngplus.seen.<id> for the seven and the seven carried powers). Every labyrinth both sides, then the fast path: the final gate opens as soon as the Trials and Awakenings are done: The Final King.",{"place":"stair_of_seven","ngplus":{"seen":["ascension","saiyas_ascension","the_watch","the_parting","redemption","iron_seal","damnation"]}},"the_final_king","final_king",flags=["campaign.awakening.full"])
for d in ROUTES: os.makedirs(d,exist_ok=True)
for rid,r in R.items():
    qs=[q for q in route_quests(r["kind"]) if not q.startswith(tuple(r.get("skip",[])))] if r.get("skip") else route_quests(r["kind"])
    obj={"id":rid,"draft":True,"about":r["about"],"ending_act":r["act"],"choices":picks(r["evil"]),"quests":qs,"expect":r["expect"]}
    body=json.dumps(obj,indent=1,ensure_ascii=False); body="{\n  // [DRAFT - Claude] Campaign-bot route. choices: dialogue id -> node id -> the goto of the option to pick. Options the bot cannot pick (a need not met) fall back to the first open option, logged.\n"+body[2:]
    for d in ROUTES: open(f"{d}/{rid.split('_',1)[1]}.json","w").write(body+"\n")
kinds=collections.Counter(q["kind"] for _,_,q in Q)
print(len(Q),"quests",dict(kinds),len(flags),"flags",len(orphan),"unset")
for rid,r in R.items(): print(rid,len([q for q in route_quests(r["kind"]) if not r.get("skip") or not q.startswith(tuple(r["skip"]))]),"quests",sum(len(v) for v in picks(r["evil"]).values()),"choices")
