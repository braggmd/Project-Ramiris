"""Second-playthrough value pass: what differs per run type, where runs feel the same, what was written to close the gaps.
Reads the flag registry, the talk files and the echo files. Every number is a count from the files, not a play measurement."""
import json, re, glob, os, collections, csv
ROOT="/home/user/oriid-s-obsidian-library/Claude"; SC=ROOT+"/scripts/"; PF="/mnt/project-files/v9-plan"
def load(f):
    s=open(f).read(); s=re.sub(r"^\s*//.*$","",s,flags=re.M); return json.loads(s)
REG={f["name"]:f for f in load(SC+"quest_flags.json")["flags"]}
DLG={}
for f in glob.glob(SC+"*/*.json"):
    if any(x in f for x in ("/quests/","/routes/","/text/","/bosses/","/cutscene","/encounters/")) or f.endswith(("personal_steps.json","lore_texts.json")): continue
    try: d=load(f)
    except Exception: continue
    if isinstance(d,dict) and "nodes" in d: DLG[d["id"]]=d
EC={k:v for k,v in DLG.items() if k.startswith("ec_")}
def readers(name,echo=None):
    r=REG.get(name,{}).get("read_by",[])
    if echo is None: return r
    return [x for x in r if x.startswith("ec_")==echo]
def table(head,rows):
    o=["| "+" | ".join(head)+" |","|"+"|".join("---" for _ in head)+"|"]
    for r in rows: o.append("| "+" | ".join(str(x) for x in r)+" |")
    return "\n".join(o)

# ---- 1. choice flags by family: set, read before the echoes, read after ----
FAM=[("origin","Origin (new identity flags)"),("fest","Festival night"),("word","Plaza word test"),("household","Household doors"),("house","Household doors"),
     ("choke","Choke scenes"),("record","Awakening record"),("rf","Rabbit Folk"),("handler","Dustveil handler"),("rhen","Rhen herd"),
     ("road","Road Gifts"),("cult","Cult stands"),("romance","Romance"),("companion","Companions"),("wade","Wade"),("saiya","Saiya"),("kaelin","Kaelin"),("lirael","Lirael")]
fam_rows=[]; fam_csv=[]
seen=set()
for pre,label in FAM:
    names=[n for n,f in REG.items() if n.split(".")[0].startswith(pre) and f["set_by"] and n not in seen]
    seen.update(names)
    if not names: continue
    before=sum(1 for n in names if readers(n,False)); after=sum(1 for n in names if readers(n))
    fam_rows.append((label if pre in("origin","fest","word","household","choke","record","rf","handler","rhen","road","cult","romance","companion","wade","saiya","kaelin","lirael") else label,pre+".*",len(names),len(names)-before,len(names)-after))
    for n in names: fam_csv.append((label,n,len(readers(n,False)),len(readers(n,True))))
merged=collections.OrderedDict()
for lab,pre,n,ub,ua in fam_rows:
    m=merged.setdefault(lab,[0,0,0,[]]); m[0]+=n; m[1]+=ub; m[2]+=ua; m[3].append(pre)
fam_table=table(["Choice family","Flag groups","Flags set","Never read before","Never read now"],[(k,", ".join(f"`{p}`" for p in v[3]),v[0],v[1],v[2]) for k,v in merged.items()])
tot_set=sum(v[0] for v in merged.values()); tot_b=sum(v[1] for v in merged.values()); tot_a=sum(v[2] for v in merged.values())

# ---- 2. first three hours: every choice flag set in the prologue and Act 1 files ----
first=[]
for did,d in sorted(DLG.items()):
    if did.startswith("ec_"): continue
    f=[p for p in glob.glob(SC+"*/"+did+".json")]
    if not f or "/prologue_act1/" not in f[0]: continue
    for n in d["nodes"]:
        for o in n.get("options",[]):
            for s in o.get("set",[]):
                if s.split(".")[0] in ("origin","fest","word","household","house","choke2","choke3","record","job","aging","pro") or s.startswith(("rf.prologue","fest.","word.")):
                    first.append((s,did,o.get("text") or o.get("line") or "")[:60])
by=collections.OrderedDict()
for s,did,t in first: by.setdefault(s,[did,t])
first_rows=[]
for s,(did,t) in by.items():
    ec=readers(s,True); rd=[x for x in readers(s,False) if x!=did]
    first_rows.append((f"`{s}`",f"`{did}`",t.replace("|","/"),", ".join(f"`{x}`" for x in rd[:2]) or "none",", ".join(f"`{x}`" for x in ec[:3]) or "none"))
n_first=len(first_rows); n_first_dead_before=sum(1 for r in first_rows if r[3]=="none" and r[4]=="none")

# ---- 3. priest hunt matrix ----
PRI=[("almoner","varn","Ysolde Varn, the Almoner"),("shepherd","kessel","Radomir Kessel, the Shepherd"),("mender","ondrak","Baltasar Ondrak, the Mender"),("reader","ruhl","Konstantin Ruhl, the Reader"),("chandler","saur","Mathilde Saur, the Chandler")]
hunt_rows=[]; before_total=0; after_total=0
for k,fk,nm in PRI:
    base=1+sum(1 for x in ("pre_good","pre_evil") if f"bs_hunt_{k}_{x}" in DLG)     # default, good, evil
    after_extra=0; parts=[]
    for v in ("lantern","iron"):
        if f"ec_hunt_{k}_{v}" in DLG: after_extra+=1; parts.append(v)
    wit=[x for x in DLG if x.startswith("ec_witness_") and not x.startswith(f"ec_witness_{fk}_")]
    wit_n=len({x.rsplit("_",1)[0] for x in wit}) if False else len(wit)//3 if wit else 0
    org=[x for x in DLG if x.startswith(f"ec_hunt_{fk}_") and x.split("_")[3] in ("orphan","escaped","family")]
    ng=f"rb_sense_{fk}" in DLG
    ways=base+after_extra+(1 if org else 0)+(1 if wit else 0)+(1 if ng else 0)
    hunt_rows.append((nm,base,"yes" if "lantern" in parts else "no","yes" if "iron" in parts else "no",f"{wit_n} earlier priests x 3 stands" if wit else "no",", ".join(x.split("_")[-1] for x in org) or "no","yes" if ng else "no",base,ways))
    before_total+=base; after_total+=ways
hunt_table=table(["Priest","Pre-fight lines before (default, good, evil)","Lantern road","Iron road","Witness of earlier stands","Origin","NG+ sense","Ways to meet them before","Ways to meet them now"],hunt_rows)

# ---- 4. romance coverage ----
ROM=[("saiya","Saiya"),("kaelin","Kaelin Windreed"),("lirael","Lirael Mossvein"),("rhen","Rhen Windmane"),("wade","Wade Merrick")]
rom_rows=[]
for k,nm in ROM:
    have=lambda s: any(s in x for x in DLG)
    parts=[("spark",f"rm_{k}_spark"),("strain",f"rm_{k}_strain"),("night",f"rm_{k}_night"),("commit",f"rm_{k}_commit"),("camp echo",f"ec_romance_{k}_camp"),("gate echo",f"ec_romance_{k}_gate")]
    rom_rows.append((nm,*["yes" if p in DLG else "NO" for _,p in parts],len(readers(f"romance.{k}",False)),len(readers(f"romance.{k}",True))))
rom_table=table(["Romance","Spark","Strain","Night","Commit","Camp echo (new)","Gate echo (new)","Readers of the commit flag before","Readers now"],rom_rows)

# ---- 5. NG+ ----
ng=collections.Counter(re.match(r"rb_([a-z]+)",x).group(1) for x in DLG if x.startswith("rb_"))
ng_rows=[(k,v) for k,v in sorted(ng.items())]
ng_table=table(["Rebirth file group","Files"],ng_rows)

# ---- 6. run types ----
def files_needing(sub): return sorted(k for k,d in EC.items() if any(sub in c for c in d.get("need",[])))
RUN=[
 ("Evil run (Heart band evil)","bs_hunt_<each>_pre_evil, hunt fights, Heart-tagged options","ec_witness_*_dark (5 priests x later hunts)","Act 1 to 2: festival, plaza and household echoes depend on the choice, not the band, so an evil first three hours reads the same as a good one with different option text"),
 ("Dark hero (Iron road, good or neutral Heart)","road gift options, Iron line at each gift","ec_road1/2/3_iron, ec_hunt_<priest>_iron, ec_witness_*_iron","Before this pass the road tell and the hunts had no reader for the Iron flags at all"),
 ("Shadow path (heart.evil_run)","Shadow thread in Acts 3 to 5","ec_witness_*_dark","Act 1 to 2 identical to an evil run"),
 ("Origin: Loving family","pro_origin_family, a1 reactions that name it","ec_origin_family, ec_hunt_saur_family","origin.family was not recorded before this pass"),
 ("Origin: Stair orphan","pro_origin_orphan, shelter kid lines","ec_origin_orphan, ec_hunt_varn_orphan","origin.orphan was not recorded before this pass"),
 ("Origin: Escaped (marked or counted)","pro_origin_escaped","ec_origin_escaped_marked, ec_origin_escaped_counted, ec_hunt_kessel_escaped","origin.escaped was not recorded before this pass"),
 ("Romance (any of five)","rm_<name>_spark, strain, night, commit","ec_romance_<name>_camp, ec_romance_<name>_gate","The commit flag had no reader; the romance ended at the night scene"),
 ("No romance","companion banter only","none (by design: the strain files cover the near miss)","Fine: a single player run reads as a quiet camp, which is the point"),
 ("New Game+","rb_run_1..7, rb_comp_*, rb_echo_*, rb_item_*, rb_seen_*, rb_seventh_*, rb_sense_*","rb_sense_kessel, rb_sense_ondrak, rb_sense_ruhl (new)","Priests were the only major NPCs who did not recognise a reborn player")]
run_table=table(["Run type","Scenes that already changed","New echo files","Gap found"],RUN)

# ---- 7. echo inventory ----
inv=collections.OrderedDict()
for did,d in sorted(EC.items()):
    g=re.match(r"ec_([a-z0-9]+)",did).group(1); inv.setdefault(g,[]).append(did)
inv_rows=[(g,len(v),", ".join(f"`{x}`" for x in v[:4])+(" ..." if len(v)>4 else "")) for g,v in inv.items()]
inv_table=table(["Group","Files","Examples"],inv_rows)

# backlog: flags set, no reader, grouped by choice-looking prefix
BOOK=("quest","sq","rq","rc","ev","ct","pq","ws","chain","labyrinth","gate","king_finger","ascension","power","raid","comp","gap","fl_","dawn","edge","epilogue","home","trial","trials","kt","lab")
back=collections.Counter(); ex={}
for n,f in REG.items():
    if f["set_by"] and not f["read_by"]:
        p=n.split(".")[0]
        if p.startswith(BOOK): continue
        back[p]+=1; ex.setdefault(p,[]).append(n)
back_rows=[(p,c,", ".join(f"`{x}`" for x in ex[p][:3])) for p,c in back.most_common(14)]
back_table=table(["Prefix","Set, never read","Examples"],back_rows)

# ---- outputs ----
doc=f"""# Second-playthrough value pass v1

[DRAFT - Claude] 2026-12-03. Question: does a second run (evil, dark hero, a different origin, a different romance, New Game+) show the player anything the first run did not? Method: the flag registry and the talk files. Every number below is a COUNT from the files. Nothing here is a play measurement, so treat "feels the same" as the finding of a read-through.

## Result

- The game recorded {tot_set} player choices in the families below. **{tot_b} of them had no reader at all** before this pass, so those choices changed nothing the player could see afterwards. After this pass {tot_a} remain.
- The three biggest gaps: **origins were never recorded** (the three Prologue origin files set no identity flag), **the Road Gifts had no reader** (so Lantern and Iron runs met the same Act 3 priests with the same lines), and **the five romances ended at the commit night** (the commit flag had no reader).
- New this pass: {len(EC)} echo files (short scenes of one to three lines that answer one choice), 3 New Game+ priest recognition files, and six origin flags (three identity, three goal). All DRAFT, all under the existing first-three-hours and Act 3 priority.
- Echo files play on their own through a new additive file-level `"need"` list. They are not part of any quest's done list, so a run that did not make the choice never sees them and no quest can stall on them.

## 1. Choice flags with and without a reader

{fam_table}

Total: {tot_set} set, {tot_b} unread before, {tot_a} unread now. A flag can be read by a quest or a branch and still never show on screen, so the second number is generous. Full list: `plan/second_playthrough_flags_v1.csv`.

## 2. First three hours: every choice the player makes, and who answers it

{table(["Flag","Set in","Option","Authored reader","Echo (new)"],first_rows)}

{n_first} choice flags are set in the Prologue and Act 1 files. {n_first_dead_before} have no reader of either kind. Echoes land in four places: the overflow shelter on Lockdown Day 1, the Almoner's hall, the teen job, and the time skip (one for each household head tasted and not chosen).

## 3. Act 3 priest hunts

{hunt_table}

Before this pass a priest hunt had one default line plus a good and an evil version. Now a hunt can also answer a Lantern or Iron road, an earlier stand against another priest, the player's origin (three pairings), and a New Game+ run. The witness files cover every priest except the one whose own flag it is. A hunt now speaks to the run in about {round(after_total/before_total,1)}x as many ways. The other lines of each hunt (fight barks, wards, defeat) are unchanged.

## 4. Romance

{rom_table}

All five romances had the same shape before this pass: a spark, a strain (the near miss), one night, a commit talk. Nothing after. Now each romance has one rest line and one line at the last camp before the final gate. Two things to note: Wade's line is written for after the Seal Break, because he is the Cult's Right Hand until then; and Saiya's stays last in time (canon: the slowest), so her camp echo should play only in Act 5.

## 5. New Game+

{ng_table}

NG+ already had a run wake (seven runs), companion same/new lines, ending echoes, items, and NPC sense lines. The gap was the priests: only Varn and Saur sensed a reborn player. Kessel, Ondrak and Ruhl now do too, from run 2 or 3.

## 6. Run types: what changes, and what still reads the same

{run_table}

## 7. Echo inventory

{inv_table}

All files: `scripts/echoes/PLAY_WHEN.md`. Each has a scene, a when, and a speaker. The game thread starts one when its `"need"` list holds and its place comes up, once.

## 8. Still the same on every run (backlog, not written)

Non-bookkeeping flags that are set and never read. These are the next candidates; I did not write them because they sit past the first three hours or Act 3 priority, or the choice is minor.

{back_table}

Bookkeeping flags (quest done, sidequest and route state, world state, gates, labyrinth state) are left out on purpose: the player is not meant to see them.

## 9. For the game and systems threads

1. **New field.** Any talk file may carry `"need": [..]`. All entries must hold; `!flag` negates; `a|b` is OR within one entry. Absent means plays whenever the quest or scene calls it. This is additive: an older loader that ignores it would play echoes unconditionally, so the loader should honour it before the import sets go live.
2. **New flags.** `origin.family`, `origin.orphan`, `origin.escaped`, `origin.goal_parents`, `origin.goal_stair`, `origin.goal_shelter` (the last three record which goal the player chose in the origin night; `origin.tally_marked` already existed).
3. **Echoes are once-only.** The game keeps a seen-set per echo id.
4. **Road tell.** `road.gift1/2/3.lantern|iron` are now read: Gift 1 at the Shelter elder, Gift 2 at Aldric Sterling, Gift 3 at the Road warden. Set the Road state flags at the gift, not at the end of the act.
"""
open(ROOT+"/plan/Second_playthrough_value_pass_v1_OPTION.md","w").write(doc)
with open(ROOT+"/plan/second_playthrough_flags_v1.csv","w",newline="") as f:
    w=csv.writer(f); w.writerow(["family","flag","readers_before_echoes","echo_readers"]); w.writerows(fam_csv)
os.makedirs(PF+"/plan",exist_ok=True)
for p in ("Second_playthrough_value_pass_v1_OPTION.md","second_playthrough_flags_v1.csv"):
    os.system(f'cp "{ROOT}/plan/{p}" "{PF}/plan/{p}"')
print(len(EC),"echo files;",tot_set,"choice flags,",tot_b,"unread before,",tot_a,"now; hunts",before_total,"->",after_total)
