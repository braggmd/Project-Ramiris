# Spoken combat lines that live in data files (scripts/encounters/*.json) and never reach the talk loader (2026-12-03).
# voice.py and voice_prep.py both read rows() so the recording script and the voice sheets carry the barks, Keeper and boss fight lines
# and companion callouts. Narration and Wade's gestures are left out: they are never recorded.
# Each row: (folder, file id, node, speaker, line, when). folder "fight_lines" = main-story boss lines; "combat_barks" = bark tier.
import json, os
HERE=os.path.dirname(os.path.abspath(__file__))
def _ld(n): return json.load(open(os.path.join(HERE,"encounters",n)))
def _each(v):
    if isinstance(v,list):
        for i,x in enumerate(v,1): yield i,x
    else: yield 1,v
def rows():
    out=[]
    b=_ld("combat_barks_v1.json")
    for fk,f in b["foes"].items():
        for ev,v in f["lines"].items():
            for i,l in _each(v): out.append(("combat_barks",f"cb_foe_{fk}",f"{ev}_{i}",f["label"],l,f"on {ev}"))
    for ck,c in b["companions"].items():
        for ev,v in c["lines"].items():
            for i,l in _each(v): out.append(("combat_barks",f"cb_comp_{ck}",f"{ev}_{i}",c["label"],l,f"on {ev}, in the party"))
    for grp in ("weave_arts","crouched_casts"):
        for a in b[grp]:
            for ck,l in a.get("first_use",{}).items():
                out.append(("combat_barks",f"cb_{grp}",f"{a['name'].lower().replace(' ','_')}_{ck}",{"saiya":"Saiya","rhen":"Rhen Windmane","kaelin":"Kaelin Windreed","lirael":"Lirael Mossvein"}[ck],l,f"first {a['name']} with them present"))
    k=_ld("boss_fight_lines_v1.json")
    for kk,kv in k["keepers"].items():
        for ev,v in kv["lines"].items():
            for i,l in _each(v): out.append(("fight_lines",f"fl_keeper_{kk}",f"{ev}_{i}",kv["name"],l,f"Keeper fight, on {ev}"))
    g=_ld("big_fight_scripts_v1.json")
    for bk,bv in g["bosses"].items():
        for ev,v in bv["lines"].items():
            for i,x in _each(v):
                if x["who"]=="Narration": continue
                out.append(("fight_lines",f"fl_boss_{bk}",f"{ev}_{i}",x["who"],x["line"],f"{bv['name']} fight, on {ev}"))
    c=_ld("companion_combat_v2.json")
    for ck,cv in c["companions"].items():
        if ck=="wade": continue   # silent: gestures only
        for ev,v in cv["lines"].items():
            for i,l in _each(v): out.append(("combat_barks",f"cc_{ck}",f"{ev}_{i}",cv["name"],l,f"callout on {ev}"))
    return out
if __name__=="__main__":
    r=rows(); print(len(r))
