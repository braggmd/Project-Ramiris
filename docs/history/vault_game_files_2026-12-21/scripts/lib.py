import json, os, re
OUT=[]
PLAY=[]
def N(id, who, line, next=None, options=None):
    d={"id":id,"who":who,"line":line}
    if options is not None: d["options"]=options
    elif next: d["next"]=next
    return d
def O(text, goto, need=None, set=None, standing=None, promise=None, adult=None, heart=None, road=None, major=None):
    d={"text":text,"goto":goto}
    if need: d["need"]=need
    if set: d["set"]=set
    if standing: d["standing"]=standing
    if promise: d["promise"]={"id":promise[0],"text":promise[1]}
    if adult: d["adult"]=True
    if heart: d["heart"]=heart
    if road: d["road"]=road
    if major: d["major_choice"]=major
    return d
BAD=[re.compile(r"\bcombo\b",re.I), re.compile(r",\s*not\s+\w+",re.I), re.compile(r"\bnot\s+\w+,\s*but\b",re.I)]
def conv(id, comment, start, nodes, scene, when, speaker, need=None):
    ids={n["id"] for n in nodes}
    assert start in ids
    for n in nodes:
        for t in [n["line"]]+[o["text"] for o in n.get("options",[])]:
            for b in BAD: assert not b.search(t), (id, t)
        if "next" in n: assert n["next"] in ids, (id,n["id"])
        for o in n.get("options",[]): assert o["goto"] in ids, (id,n["id"],o["goto"])
    obj={"id":id,"draft":True,"start":start,"nodes":nodes}
    if need: obj["need"]=list(need)   # file-level checks, all must hold for the file to play (additive 2026-12-03, used by echo files)
    OUT.append((id, comment, obj))
    PLAY.append((id, scene, when, speaker))
def write(dirs, manifest_title, manifest_path):
    for d in dirs: os.makedirs(d, exist_ok=True)
    for id, comment, obj in OUT:
        body=json.dumps(obj, indent=2, ensure_ascii=False)
        body="{\n  // [DRAFT - Claude] "+comment+"\n"+body[2:]
        for d in dirs:
            open(os.path.join(d,id+".json"),"w").write(body+"\n")
    lines=["# "+manifest_title,"","[DRAFT - Claude] One line per conversation file: the scene it belongs to, when the game should start it, and the speaker name to pass to `Converse`. Heart tags are on options as `\"heart\": \"good\"` or `\"evil\"` (absent = neither). `road` and `major_choice` are extra fields for the Compass and for the Major choices list (`Claude/story/Major_choices_v1_OPTION.md`); the loader ignores them today. A file-level `need` list (additive, 2026-12-03) holds checks that must all hold for the file to play; each check is a flag, `!flag`, or `a|b` for either.","","| File | Scene | When it plays | Speaker |","|---|---|---|---|"]
    for id, scene, when, sp in PLAY:
        lines.append(f"| `{id}.json` | {scene} | {when} | {sp} |")
    for d in dirs:
        open(os.path.join(d,manifest_path),"w").write("\n".join(lines)+"\n")
    print(len(OUT),"files")
# Short list-of-three check (2026-12-03, the build's StoryLint flags these). Opt-in for new generators; older files still hold some.
THREE=re.compile(r"\b([\w']+(?: [\w']+)?), ([\w']+(?: [\w']+)?)(?:, (?:and|or) |,? (?:and|or) )([\w']+(?: [\w']+)?)[.!?,]",re.I)
def no_three(id,t):
    assert not THREE.search(t), ("list of three",id,t)
    for sent in re.split(r"(?<=[.!?])\s+",t):   # longer form: three comma parts, a short middle one, the last opening with and/or
        parts=[p.strip() for p in sent.split(",")]
        if len(parts)>=3 and re.match(r"(and|or)\b",parts[-1],re.I) and len(parts[-2].split())<=3: assert False, ("list of three",id,t)
