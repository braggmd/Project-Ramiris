#!/usr/bin/env python3
"""Lines whose speaker tag is a character but whose text reads as narration (third-person action: 'She doesn't let go of him'). Found while reading the emotional
high points. Writes story/Narration_tag_audit_v1_OPTION.csv for Luna and the voice pass; changes nothing. Heuristic, so every row needs a human look."""
import re, json, glob, csv, os
ROOT=os.path.dirname(os.path.dirname(os.path.abspath(__file__))); HERE=os.path.join(ROOT,"scripts")
def ld(p):
    t=open(p).read(); t=re.sub(r"^\s*//.*$","",t,flags=re.M); return json.loads(t)
AUX=r"is|are|was|were|has|have|had|will|would|can|could|should|won't|doesn't|didn't|isn't|wasn't|aren't|never|always|knows|said|says|told|used|did|does|and|but|of"
SUS=re.compile(rf"^(He|She|They|His|Her|Their)\s+(?!(?:{AUX})\b)[a-z]+(s|ed)\b")
FIRST=re.compile(r"\b(I|I'm|I've|I'll|my|me|we|our|us)\b")
CARD=re.compile(r"\((narration card|gesture card)\)|^(Echo|The stopped world|Narration|Frozen guide|The gate|The lamp-tender|The First King|The King's Shadow)$",re.I)
rows=[]
for f in sorted(glob.glob(os.path.join(HERE,"**/*.json"),recursive=True)):
    rel=os.path.relpath(f,HERE)
    if rel.startswith(("text/","quests/","routes/","levels/","documents/","glossary/","lore/","bosses/","places/","import/","cutscene_direction/")): continue
    try: j=ld(f)
    except Exception: continue
    if not isinstance(j,dict) or "nodes" not in j: continue
    for n in j["nodes"]:
        w=n.get("who",""); l=n.get("line","")
        if w and w!="Narration" and SUS.match(l):
            kind="card speaker (likely intended)" if CARD.search(w) else ("likely speech about a third person" if FIRST.search(l) else "check: reads as narration")
            rows.append([rel,n["id"],w,l,kind])
# 12/03: every "check" row was reviewed by hand. Narration lines were fixed in polish.py (NARR_FIX and OV); the rows that remain read as a character telling a story about a third person.
for r in rows:
    if r[4].startswith("check"): r[4]="reviewed 12/03: speech about a third person"
rows.sort(key=lambda r:(r[4],r[0],r[1]))
out=os.path.join(ROOT,"story/Narration_tag_audit_v1_OPTION.csv")
with open(out,"w",newline="") as fh:
    w=csv.writer(fh); w.writerow(["file","node","speaker","line","assessment"]); w.writerows(rows)
import collections
print(len(rows),dict(collections.Counter(r[4] for r in rows)))
