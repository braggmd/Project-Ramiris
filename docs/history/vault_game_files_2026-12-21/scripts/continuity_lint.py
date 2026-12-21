# Continuity lint over every talk file in Claude/scripts/*/ (coordinator relay 22:36Z, 12/02/2026). Report only; fixes go in the generators.
import json, re, glob, collections, os, sys
SC=os.path.dirname(os.path.abspath(__file__))
def load(f):
    try: return json.loads(re.sub(r'^\s*//.*$','',open(f).read(),flags=re.M))
    except Exception: return None
CONV={}
for f in sorted(glob.glob(SC+"/*/*.json")):
    d=load(f)
    if isinstance(d,dict) and "nodes" in d: CONV[os.path.relpath(f,SC)]=d
texts=[]  # (file, node, kind, text)
sets=set(); needs=[]
for f,d in CONV.items():
    for n in d["nodes"]:
        texts.append((f,n["id"],"line",n["who"],n["line"]))
        for s in n.get("set",[]) or []: sets.add(s)
        for o in n.get("options",[]):
            texts.append((f,n["id"],"option","player",o["text"]))
            for s in o.get("set",[]): sets.add(s)
            for x in o.get("need",[]): needs.append((f,n["id"],x))
# flags set by systems data or code
reg=set()
for p in ["/mnt/project-files/v9-data/data/flags.json",SC+"/../data/v9-m3/data/flags.json",SC+"/quest_flags.json"]:
    if os.path.exists(p):
        reg|=set(re.findall(r'"([a-z_]+(?:\.[a-z0-9_<>]+)+(?:=[a-z_|]+)?)"',open(p).read()))
        if p.endswith("quest_flags.json"): reg|={f["name"] for f in json.load(open(p))["flags"] if f["set_by"]}   # code-set names too (12/03)
CHK=[
 ("removed: the Vestal",r"\b(Vestal|Ottilie|Krenn)\b"),
 ("removed: lamp-bearer motifs",r"lamp line|lamp-bearer|lent shade|Lamp-Thie|Cult lamp|Chandler's lamp|lamp network"),
 ("hidden rule: meters named in talk",r"\b(virtue|virtues|Heart meter|the Heart|Temperance|Diligence|Chastity|Humility|Kindness|Charity|Patience)\b"),
 ("spelling: Remiris in talk (the being is Ramiris; Remiris only as the soul-core word)",r"\bRemiris\b"),
 ("spelling: Novak without the accent",r"\bNovak\b"),
 ("spelling: New Castle (now the Council Hall)",r"\bNew Castle\b"),
 ("old name: Tamsin Rook",r"Tamsin Rook"),
 ("removed: oil (Oriid's card 12/04: tallow, pitch, wax or grease)",r"\b[Oo]il(s|ed|y)?\b"),
 ("word ban: blood (violence without gore, consistency pass 12/04)",r"\b[Bb]lood"),
]
out=collections.defaultdict(list)
for f,nid,kind,who,t in texts:
    for name,pat in CHK:
        if re.search(pat,t,re.I if name.startswith("compass") or name.startswith("hidden") else 0):
            out[name].append(f"`{f}` {nid} ({who}): {t[:110]}")
# the dead: Prologue fingers speaking outside the Prologue
DEAD={"Tamsin Horne":"prologue","Pip Arden":"prologue","Nell Fane":"prologue","Ottilie Krenn":"cut"}
for f,nid,kind,who,t in texts:
    for nm,where in DEAD.items():
        if who.startswith(nm) and not (os.path.basename(f).startswith(("kf_rook_dais","kf_arden_dais","kf_fane_dais"))):
            out["dead characters speaking"].append(f"`{f}` {nid}: {who}")
# needs never set
def base(x): return x.lstrip("!").split("|")[0]
setbase=set(s.split("=")[0] for s in sets)|set(r.split("=")[0] for r in reg)
prefixes=set(r.split(".")[0] for r in reg)
for f,nid,x in needs:
    for alt in x.lstrip("!").split("|"):
        b=alt.split("=")[0]
        if x.startswith("!"): continue
        if b not in setbase and not any(b.startswith(p) for p in ["companion.","romance.","comp.","household.","profile","garden.","labyrinth.","power.","world.","clock","rf.state","ending.","heart.","ws.","origin."]):
            out["flags needed but never set in talk or the registry"].append(f"`{f}` {nid}: {alt}")
lines=["# Continuity lint (generated)","",f"Talk files: {len(CONV)}. Spoken lines and options checked: {len(texts)}. Flags set in talk: {len(sets)}. Registry flags read: {len(reg)}.",""]
for k in [c[0] for c in CHK]+["dead characters speaking","flags needed but never set in talk or the registry"]:
    v=out.get(k,[])
    lines+=[f"## {k}: {len(v)}",""]+[f"- {x}" for x in v[:60]]+([f"- ...and {len(v)-60} more"] if len(v)>60 else [])+[""]
open(sys.argv[1] if len(sys.argv)>1 else "/dev/stdout","w").write("\n".join(lines)+"\n")
for k in out: print(k,len(out[k]))
