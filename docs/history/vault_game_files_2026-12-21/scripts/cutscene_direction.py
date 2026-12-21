#!/usr/bin/env python3
"""Cutscene direction finals: camera (derived from the shot data), lighting, blocking, sound and music per shot or beat, tied to art pages,
portraits and the music cue sheet. Writes cutscene_direction/direction.json and story/Cutscene_direction_finals_v1_OPTION.md; mirrors to project files.
The cutscene files themselves are not changed; direction is additive data the game can read later. Checks: shot counts and node ids match the files,
cue ids exist in systems/Music_brief_cue_sheet_SFX_v1_OPTION.md, art files exist, lint (no ', not X', no button names, no model names)."""
import json, re, os, glob, math, shutil, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from cutscene_direction_data1 import TALK, CS_DIR
import cutscene_direction_data2  # noqa: F401  (fills CS_DIR)
import cutscene_direction_data3  # noqa: F401  (adds the Seventh Gate and Celestial turn talk entries)
import cutscene_direction_data4  # noqa: F401  (Wade's duel cards, Cassius on the roof, Cassius's last words)
import cutscene_direction_data6  # noqa: F401  (Stone Day, six faces, priest falls, Cassius falls, the window; 12/04)
from cutscene_direction_data5 import GROUPS as GROUPS5  # temple opening, boss intros, the false moon's halls (12/03)
from cutscene_direction_data3 import FIGHTS
from cutscene_direction_data4 import Changes
ROOT=os.path.dirname(os.path.dirname(os.path.abspath(__file__))); HERE=os.path.join(ROOT,"scripts"); MIR="/mnt/project-files/v9-plan"
def ld(p):
    t=open(p).read(); t=re.sub(r"^\s*//.*$","",t,flags=re.M); return json.loads(t)
BAD=[re.compile(r"\bcombo\b",re.I),re.compile(r",\s*not\s+\w+",re.I),re.compile(r"\bnot\s+\w+,\s*but\b",re.I),
     re.compile(r"\b(LB|RB|LT|RT)\b"),re.compile(r"\b(Opus|Sonnet|Haiku|Fable|claude-)\b",re.I),re.compile(r"\b(favor|color|lamp-bearer|lamp shrine)\b",re.I),
     re.compile(r"blood|gore",re.I)]
OKWORDS=re.compile(r"no (wound|wet|gore|blood)|never as gore|no gore|gore sounds|no blood|wet sound|wet-free",re.I)
def chk(s,where):
    for b in BAD:
        for m in b.finditer(s):
            ctx=s[max(0,m.start()-24):m.end()+16]
            if b.pattern.startswith("blood|gore") and (OKWORDS.search(ctx) or OKWORDS.search(s)): continue
            raise AssertionError((where,ctx))
# ---- cue ids from the sheet
sheet=open(os.path.join(ROOT,"systems/Music_brief_cue_sheet_SFX_v1_OPTION.md")).read().replace("\\_","_")
CUES=set(re.findall(r"^\| ([a-z][a-z0-9_]+) \|",sheet,flags=re.M))
STING=set(re.findall(r"^\| (sting_[a-z0-9_]+|motif_[a-z]+) \|",sheet,flags=re.M))
POWERS=["pyre","hoarfrost","volt","aqua","thrum","draw","dawnlight"]
END_IDS=[e["id"] for e in ld(os.path.join(HERE,"endings/ending_cycle.json"))["endings"]]+["the_unmaking","the_final_king"]
NAMED={"sting_cassius","sting_wade","sting_celestial"}
PROPOSED={c["id"] for c in json.load(open(os.path.join(HERE,"cutscene_direction/cue_additions_DRAFT.json")))["cues"]}
VALID=PROPOSED|NAMED|CUES|STING|{f"motif_{p}" for p in POWERS}|{f"sting_end_{e}" for e in END_IDS}|{"celestial_tone","none"}|{f"sting_trial_{p}" for p in POWERS}
def valid_cue(c): return c in VALID
def lens(f):
    return "ultra-wide" if f>=85 else "wide" if f>=70 else "normal-wide" if f>=55 else "normal" if f>=40 else "long" if f>=30 else "tight long"
def height(y):
    return "below ground" if y<0 else "child height or lower" if y<1.0 else "low" if y<1.3 else "eye level" if y<1.95 else "raised" if y<6 else "high crane"
def cam_text(s,actors):
    fr=s["from"]; t=f'{lens(s["fov"])} {s["fov"]} deg, {height(fr[1])}'
    to=s.get("to")
    if to:
        d=math.dist(fr,to); t+=f', slow drift {d:.1f} m over {s["seconds"]:g} s'
    else: t+=", locked"
    look=s.get("look")
    if look:
        dy=look[1]-fr[1]; dist=max(1.0,math.hypot(look[0]-fr[0],look[2]-fr[2]))
        ang=math.degrees(math.atan2(dy,dist))
        if ang>=20: t+=", tilted up at the sky"
        elif ang<=-12: t+=", looking down"
    if s.get("look_actor"): t+=f', on {s["look_actor"]}'
    return t
def main():
    cues_used=set(); out={"schemaVersion":1,"status":"DRAFT","draft":True,
       "about":"Direction for cutscenes and talk-driven story beats: camera, lighting, blocking, sound and music per shot or beat. Additive data; the cutscene files are unchanged. Camera text is derived from each file's own shot data. Cue ids come from systems/Music_brief_cue_sheet_SFX_v1_OPTION.md.",
       "source":"Claude/scripts/cutscene_direction.py (story thread)","cutscenes":{},"talk":{},"fights":{}}
    files={os.path.basename(f)[:-5]:f for f in glob.glob(os.path.join(HERE,"cutscenes/cs_*.json"))}
    assert set(CS_DIR)==set(files),(set(files)-set(CS_DIR),set(CS_DIR)-set(files))
    for cid,d in sorted(CS_DIR.items()):
        j=ld(files[cid]); assert len(d["shots"])==len(j["shots"]),(cid,len(d["shots"]),len(j["shots"]))
        shots=[]
        for i,(sd,s) in enumerate(zip(d["shots"],j["shots"])):
            row={"n":i+1,"seconds":s["seconds"],"caption":s.get("line") or s.get("answer") or "","who":s.get("who"),"camera":cam_text(s,j["actors"]),**sd}
            shots.append(row)
            for k in ("light","block","sfx","music"):
                if k in sd: chk(sd[k],f"{cid}#{i+1}.{k}")
        for k in ("job","light"): chk(d[k],f"{cid}.{k}")
        chk(d["music"]["plan"],f"{cid}.music")
        for c in d["cues"]: assert valid_cue(c),(cid,c); cues_used.add(c)
        assert valid_cue(d["music"]["cue"]) or d["music"]["cue"]=="none",(cid,d["music"]["cue"])
        for a in d["art"]:
            p=a.split(" (")[0]
            if p.endswith((".html",".md")): assert os.path.exists(os.path.join(ROOT,p)),(cid,p)
        out["cutscenes"][cid]=dict(title=j.get("title"),scene=j.get("scene"),anchor=j.get("anchor"),job=d["job"],light=d["light"],music=d["music"],art=d["art"],cues=d["cues"],shots=shots)
    tfiles={}
    for f in glob.glob(os.path.join(HERE,"**/*.json"),recursive=True):
        b=os.path.basename(f)[:-5]
        if b in TALK and "import/" not in f: tfiles[b]=f
    for tid,d in TALK.items():
        j=ld(tfiles[tid]); nodes=[n["id"] for n in j["nodes"]]
        assert set(nodes)==set(d["beats"]),(tid,set(nodes)^set(d["beats"]))
        beats=[]
        for n in j["nodes"]:
            b=d["beats"][n["id"]]; beats.append({"node":n["id"],"who":n.get("who"),"line":n.get("line"),**b})
            for k,v in b.items(): chk(v,f"{tid}.{n['id']}.{k}")
        for k in ("job","camera_rule","light","length"): chk(d[k],f"{tid}.{k}")
        chk(d["music"]["plan"],f"{tid}.music")
        for c in d["cues"]: assert valid_cue(c),(tid,c); cues_used.add(c)
        for a in d["art"]:
            p=a.split(" (")[0]
            if p.endswith((".html",".md")): assert os.path.exists(os.path.join(ROOT,p)),(tid,p)
        out["talk"][tid]={k:v for k,v in d.items() if k!="beats"}; out["talk"][tid]["beats"]=beats
    for fid,d in FIGHTS.items():
        for k in ("job","camera_rule","light","sfx","notes"): chk(d[k],f"{fid}.{k}")
        chk(d["music"]["plan"],f"{fid}.music")
        for c in d["cues"]: assert valid_cue(c),(fid,c); cues_used.add(c)
        for x in d["art"]:
            p=x.split(" (")[0]
            if p.endswith((".html",".md")): assert os.path.exists(os.path.join(ROOT,p)),(fid,p)
        out["fights"][fid]=d
    od=os.path.join(HERE,"cutscene_direction"); os.makedirs(od,exist_ok=True)
    json.dump(out,open(os.path.join(od,"direction.json"),"w"),indent=1,ensure_ascii=False)
    md_text=md(out); open(os.path.join(ROOT,"story/Cutscene_direction_finals_v1_OPTION.md"),"w").write(md_text)
    for sub,src,dst in [("scripts/cutscene_direction","cutscene_direction/direction.json","direction.json")]:
        os.makedirs(os.path.join(MIR,sub),exist_ok=True); shutil.copy(os.path.join(od,"direction.json"),os.path.join(MIR,sub,"direction.json"))
    os.makedirs(MIR+"/story",exist_ok=True); open(MIR+"/story/Cutscene_direction_finals_v1_OPTION.md","w").write(md_text)
    n=sum(len(c["shots"]) for c in out["cutscenes"].values())
    print("cutscenes",len(out["cutscenes"]),"shots",n,"talk",len(out["talk"]),"beats",sum(len(t["beats"]) for t in out["talk"].values()),"cues",len(cues_used))
def esc(s): return str(s).replace("|","/").replace("\n"," ")
def md(out):
    L=["POSITION Cutscene direction finals v1 (Claude): OPTION, paper only. Camera, lighting, blocking, sound and music for every cutscene file and for the three priority sequences (the Prologue Dais, the first Pyre Embodiment and the Seal Break), tied to the art pages, the portraits and the music cue sheet. Additive: no cutscene file was changed. Luna owns wording, Oriid owns staging, GW owns the loader.\n",
       "# Cutscene direction finals v1 (DRAFT)\n",
       "Claude · 2026-12-03. Data: `Claude/scripts/cutscene_direction/direction.json` (generated by `Claude/scripts/cutscene_direction.py`; shot counts, talk node ids, music cue ids and art files are all checked). Camera text for the cutscene files is derived from each file's own `fov`, `from`, `to` and `look`, so it cannot drift from the shots. Everything else is direction.\n",
       "## House rules for every shot\n",
       "These come from Oriid's locked art picks and the audio brief, not from me.\n",
       "- **Light.** Dusk key; amber lamps against blue-violet shadow; shadows never black, lamps never yellow-white. Emissives stay below white so the toon bands do not blow out. Power colours are the only saturated hues at night (Pyre key colour `#ff7a2e`). Flat materials, no outlines (`Claude/art/Art_style_honing_v1_OPTION.md`).\n",
       "- **Violence.** Full, with no blood or gore: wounds give off a faint glassy light; death outside the city is a flash then white stone. No wet or gore sounds anywhere (`Claude/systems/Music_brief_cue_sheet_SFX_v1_OPTION.md`).\n",
       "- **Silence rule.** Quiet is allowed and often right. A story scene holds the music; most of these scenes have none under the key line.\n",
       "- **Faces.** Dialogue portraits use five expressions (neutral, glad, angry, afraid, sly); companions add tender, flustered, hurt, longing, devoted, resolve and grief. Cassius's anger is a narrowing, never a raised voice. Wade has no melody, only a low cello drone, and no speech except one line in the Epilogue.\n",
       "- **Reduce flashes.** Every flash named here (kills, moon crack, Embodiment, Volt and Dawnlight bursts) must obey the setting: a slower fade and a steady glow, never more than three flashes a second.\n",
       "- **Sound ids.** Only `story_card` exists as an engine sound id today. Every other sound below is a wanted cue for the audio pass.\n"]
    # priority
    L.append("## Priority 1 to 3: the three sequences you named\n")
    order=[("pro_speech","1. The Prologue Dais"),("emb_first_surge","2. Pyre's first Embodiment"),("emb_first_after",None),("cs_4_seal_break","3. The Seal Break"),("a4c_seal_break",None)]
    for key,head in order:
        if head: L.append(f"### {head}\n")
        if key in out["talk"]:
            t=out["talk"][key]
            L+=[f"#### {t['title']} (`{key}`, talk, {t['scene']})\n",f"**Job.** {t['job']}\n",f"**Camera rule.** {t['camera_rule']}\n",f"**Light.** {t['light']}\n",f"**Music.** `{t['music']['cue']}`, {t['music']['step']}. {t['music']['plan']}\n",f"**Length.** {t['length']}\n","**Art.** "+"; ".join(f"`{a}`" for a in t["art"])+"\n",
                "| Node | Line | Camera | Light | Blocking | Sound | Music |","|---|---|---|---|---|---|---|"]
            for b in t["beats"]:
                L.append(f"| `{b['node']}` | {esc((b['who'] or '')+': '+(b['line'] or ''))} | {esc(b['cam'])} | {esc(b['light'])} | {esc(b['block'])} | {esc(b['sfx'])} | {esc(b['music'])} |")
            L.append("")
        else:
            c=out["cutscenes"][key]
            L+=[f"#### {c['title']} (`{key}`, {c['scene']}, anchor `{c['anchor']}`)\n",f"**Job.** {c['job']}\n",f"**Light.** {c['light']}\n",f"**Music.** `{c['music']['cue']}`, {c['music']['step']}. {c['music']['plan']}\n","**Art.** "+"; ".join(f"`{a}`" for a in c["art"])+"\n",
                "| # | s | Caption or line | Camera (from the file) | Light | Blocking | Sound | Music |","|---|---|---|---|---|---|---|---|"]
            for s in c["shots"]:
                L.append(f"| {s['n']} | {s['seconds']:g} | {esc((s['who']+': ' if s['who'] else '')+s['caption'])} | {esc(s['camera'])} | {esc(s['light'])} | {esc(s['block'])} | {esc(s['sfx'])} | {esc(s.get('music',''))} |")
            L.append("")
    # rest by act
    groups=[("Prologue",["cs_p_cascade","cs_p_citadel_stair"]),("Act 1",["cs_1_time_skip","cs_1_stone_day","cs_1_awakening","cs_1_pyre_gate","cs_1_second_cascade"]),("Act 2",["cs_2_open_map","cs_2_spine_gate"]),("Act 3",["cs_3_six_faces","cs_3_warrenkin_gate","cs_hunt_almoner_fall","cs_hunt_shepherd_fall","cs_hunt_mender_fall","cs_hunt_reader_fall","cs_hunt_chandler_fall","cs_3_bell"]),("Act 4",["cs_4_counter_starts","cs_4_late_key"]),("Act 5",["cs_5_tomb","cs_5_door","cs_5_cassius_falls","cs_5_accounts","cs_5_moon_gate","cs_5_celestial","cs_5_window"]),("Epilogue and endings",["cs_ep_home","cs_end_ascension","cs_end_saiya","cs_end_watch","cs_end_parting","cs_end_redemption","cs_end_iron","cs_end_damnation","cs_end_unmaking","cs_end_final_king"])]
    seen={"cs_4_seal_break"}
    for g,ids in groups:
        L.append(f"## {g}\n")
        for cid in ids:
            assert cid in out["cutscenes"],cid; seen.add(cid); c=out["cutscenes"][cid]
            L+=[f"### {c['title']} (`{cid}`)\n",f"**Job.** {c['job']} **Light.** {c['light']} **Music.** `{c['music']['cue']}`, {c['music']['step']}: {c['music']['plan']}\n","**Art.** "+"; ".join(f"`{a}`" for a in c["art"])+"\n",
              "| # | s | Caption or line | Camera (from the file) | Light | Blocking | Sound | Music |","|---|---|---|---|---|---|---|---|"]
            for s in c["shots"]:
                L.append(f"| {s['n']} | {s['seconds']:g} | {esc((s['who']+': ' if s['who'] else '')+s['caption'])} | {esc(s['camera'])} | {esc(s['light'])} | {esc(s['block'])} | {esc(s['sfx'])} | {esc(s.get('music',''))} |")
            L.append("")
    assert seen==set(out["cutscenes"]),(set(out["cutscenes"])-seen)
    L+=["## The Seventh Gate and the Celestial's turn (added 2026-12-03)\n","The art thread's storyboards proposed notes for 14 frames of these. Story thread: confirmed where they match canon and the file, replaced where they did not, and every node of each file now has a beat. Board: `Claude/art/Cutscene_storyboards_v1_OPTION.md`.\n"]
    for key in ("rb_seventh_wake","rb_seventh_dais","rb_seventh_gate","cel_notice","cel_tear"):
        t=out["talk"][key]
        L+=[f"### {t['title']} (`{key}`, talk, {t['scene']})\n",f"**Job.** {t['job']}\n",f"**Camera rule.** {t['camera_rule']}\n",f"**Light.** {t['light']}\n",f"**Music.** `{t['music']['cue']}`, {t['music']['step']}. {t['music']['plan']}\n",
            "| Node | Line | Camera | Light | Blocking | Sound | Music |","|---|---|---|---|---|---|---|"]
        for b in t["beats"]:
            L.append(f"| `{b['node']}` | {esc((b['who'] or '')+': '+(b['line'] or ''))} | {esc(b['cam'])} | {esc(b['light'])} | {esc(b['block'])} | {esc(b['sfx'])} | {esc(b['music'])} |")
        L.append("")
    for key,f in out["fights"].items():
        L+=[f"### {f['title']} (`{key}`, fight frame, {f['scene']})\n",f"**Job.** {f['job']}\n",f"**Camera rule.** {f['camera_rule']}\n",f"**Light.** {f['light']}\n",f"**Sound.** {f['sfx']}\n",f"**Music.** `{f['music']['cue']}`, {f['music']['step']}. {f['music']['plan']}\n",f"**Note.** {f['notes']}\n"]
    L+=["## Wade's duel and Cassius (added 2026-12-03)\n","The art thread's boards (Wade's Fight Intro, Cassius: Roof and Last Words) proposed notes for these. Story thread: confirmed where they match canon, replaced where they did not. Every node has a beat. What changed:\n"]
    for k,v in Changes.items():
        L.append(f"**{k}.**\n"); L+=[f"- {x}" for x in v]; L.append("")
    for key in ("bs_army_wade_pre","bs_army_wade_pre_good","bs_army_wade_pre_evil","bs_army_wade_formation_call","bs_army_wade_ward","bs_army_wade_defeat","a4c_rooftop","a5m_cassius_last"):
        t=out["talk"][key]
        L+=[f"### {t['title']} (`{key}`, talk, {t['scene']})\n",f"**Job.** {t['job']}\n",f"**Camera rule.** {t['camera_rule']}\n",f"**Light.** {t['light']}\n",f"**Music.** `{t['music']['cue']}`, {t['music']['step']}. {t['music']['plan']}\n",
            "| Node | Line | Camera | Light | Blocking | Sound | Music |","|---|---|---|---|---|---|---|"]
        for b in t["beats"]:
            L.append(f"| `{b['node']}` | {esc((b['who'] or '')+': '+(b['line'] or ''))} | {esc(b['cam'])} | {esc(b['light'])} | {esc(b['block'])} | {esc(b['sfx'])} | {esc(b['music'])} |")
        L.append("")
    for title,text,keys in GROUPS5:
        L+=[f"## {title} (added 2026-12-03)\n",text+"\n"]
        for key in keys:
            t=out["talk"][key]
            L+=[f"### {t['title']} (`{key}`, talk, {t['scene']})\n",f"**Job.** {t['job']} **Length.** {t['length']}\n",f"**Camera rule.** {t['camera_rule']}\n",f"**Light.** {t['light']}\n",f"**Music.** `{t['music']['cue']}`, {t['music']['step']}. {t['music']['plan']}\n",
                "| Node | Line | Camera | Light | Blocking | Sound | Music |","|---|---|---|---|---|---|---|"]
            for b in t["beats"]:
                L.append(f"| `{b['node']}` | {esc((b['who'] or '')+': '+(b['line'] or ''))} | {esc(b['cam'])} | {esc(b['light'])} | {esc(b['block'])} | {esc(b['sfx'])} | {esc(b['music'])} |")
            L.append("")
    L+=["## Music cue sheet gaps found while directing\n",
        "- The sheet had stingers for seven endings and the game has nine. The briefs for the two missing ones, `lucendra_unmade` (The Unmaking) and `lucendra_final` (The Final King), and for a short first-Embodiment stinger, `emb_first_surge`, are in `Claude/story/Music_cue_briefs_Unmaking_FinalKing_Embodiment_v1_OPTION.md`. This direction already uses those three ids, marked PROPOSED.",
        "- The Seal Break wants the Celestial's tone available as a 20-second ambience bed that can start before any fight. The sheet defines it as a cue only inside the moon scenes.",
        "- The Dais speech wants nothing from the sheet but the band's cut and `festival_attack` on the horn. That is deliberate.\n",
        "## For GW and the audio thread\n",
        "- **Loader.** `direction.json` is not read by anything yet. A first step is to read only `music.cue` per cutscene and `shots[i].music` and fire them; light, blocking and sound are for the art and audio threads. The cutscene files and PLAY_WHEN are unchanged, so nothing breaks if it is ignored.",
        "- **Talk-driven beats.** The Dais speech, the first Embodiment and the post-fight voice are conversations, not cutscene files. Their camera plan is a request for the dialogue camera, keyed by node id.",
        "- **Sound.** The wanted sound cues are listed in each table's Sound column; none are engine ids yet except `story_card`.",
        "- **Flashes.** The flashes in the Cascade kills, the Embodiment and the moon crack must route through the Reduce flashes setting.\n",
        "## Guesses\n","All camera moves, light notes and sound ideas are mine, in service of Oriid's locked art and audio picks. The Dais camera rule (never leave the crawl-gap) follows the beat sheet and the level notes. Oriid owns staging; this is a first complete pass for him to overrule.\n"]
    return "\n".join(L)+"\n"
main()
