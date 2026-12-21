#!/usr/bin/env python3
"""Spoiler audit (2026-12-03): every player-facing string written today, checked against the spoiler guard
(release/Press_kit_and_FAQ_v2_OPTION.md). Prints each hit with its file, key path and string. Classification is done by hand
in story/Spoiler_audit_2026-12-03_v1_OPTION.md. Talk files are story-gated and out of scope (they play at their moment)."""
import json, os, re, sys, glob
ROOT=os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
TERMS={
 "celestial":r"\bCelestial\b","moon":r"\bmoons?\b","prison":r"\bprison\b","wade":r"\bWade\b","rabbit":r"\bRabbit\b","edge_gap":r"\bgaps?\b.*\bedge\b|\bedge\b.*\bgaps?\b",
 "last_labyrinth":r"\b(last|hidden|eighth) labyrinth\b|\bfinal gate\b|\bShadow\b|\bVeiled Flame\b",
 "ending_place":r"\b(seal stone|stair of seven|black seam|iron ring|tether line|window room)\b",
 "ending_name":r"\b(Ascension|The Watch|The Parting|Redemption|Iron Seal|Damnation|Unmaking|Unmade|Final King)\b",
 "priest":r"\b(Shepherd|Almoner|the Reader|Chandler|Mender|five fingers|six priests)\b",
 "cult_aim":r"\b(the Unknown|army of)\b","being":r"\bRamiris\b","cycle":r"\b(regression|rebirth|reborn|New Game\+|NG\+)\b",
 "vessel":r"\bvessel\b","awakening_grants":r"\bAwakening\b.*\b(grants?|gives?|soul)\b",
}
FILES=["scripts/text_v9/*.json","scripts/text/options_combat.json","scripts/text/coop_text.json","scripts/text/loading_tips.json",
 "scripts/text/field_grammar_notebook.json","scripts/text/achievements.json","scripts/text/foe_codex.json","scripts/text/people_codex.json","release/Steam_store_page_draft_v3_OPTION.md",
 "release/Trailers_combat_v2_OPTION.md","release/Press_kit_and_FAQ_v2_OPTION.md"]
def strings(o,path=""):
    if isinstance(o,str): yield path,o
    elif isinstance(o,dict):
        for k,v in o.items():
            if k in ("about","source","note","notes","find","buildAsk","state","status","comment","art_fx","gates","cut_from_front_end"): continue
            yield from strings(v,path+"/"+k)
    elif isinstance(o,list):
        for i,v in enumerate(o): yield from strings(v,f"{path}[{i}]")
hits=[]; n=0
for g in FILES:
    for f in sorted(glob.glob(os.path.join(ROOT,g))):
        rel=os.path.relpath(f,ROOT)
        if f.endswith(".json"):
            it=strings(json.loads(re.sub(r"^\s*//.*$","",open(f).read(),flags=re.M)))
        else:
            it=((f"line {i+1}",l) for i,l in enumerate(open(f)))
        for p,s in it:
            n+=1
            for t,rx in TERMS.items():
                if re.search(rx,s): hits.append((rel,p,t,s.strip()[:220]))
print("strings",n,"hits",len(hits))
for h in hits: print(" | ".join(h))
