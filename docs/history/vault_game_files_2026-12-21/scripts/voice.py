# SUPERSEDED 2026-12-04 by voice_export_game.py (reads the game's own files). Kept for the vault-side v1 only; writes to archive/.
# Builds the voice recording script from every dialogue file and cutscene. Run: python3 voice.py
import json,glob,re,collections,csv,io
def load(f):
    s=open(f).read(); s=re.sub(r"^\s*//.*$","",s,flags=re.M); return json.loads(s)
MERGE={"Katrina":"Katrina Novák","Cassius":"Cassius Thorne","Aldric":"Aldric Sterling","Wade":"Wade Merrick","Stall keeper":"Stall-keeper","{household}":"Household parent (the player's household)","Listener":"Last Listener"}
TEXT={"Prompt","Echo","Second door","The Shallows","The wall","The cat","White-stone figure","Whisper Shard","Wall plaque","Ransom note","Door glyph","The moon gate","Ringing door","Cold door","{speaker}","(caption)"}
NARR=re.compile(r"^(He|She|They|It|His|Her|Their|The|A|An|Your|You|Across|Behind|After|Far)\b")
FIXED={"The fight is over.","What is left is the choice.","The fire's low.","You sit together until the fire's out."}
NSTART=re.compile(r"^(He|She|His|Her|Days later|Behind|Across|Far above|After a while|Its|It's already|Your parent)\b")
STAND=re.compile(r"a3_stand_")
def sentences(line):
    return [x for x in re.split(r"(?<=[.!?])\s+",line.strip()) if x]
def split(who,line,fid):
    """Returns (spoken text, narration text)."""
    if who in TEXT: return "",line
    if who=="Wade Merrick": return ("",line)   # Wade never speaks (Oriid 12/05)
    if STAND.match(fid) and '"' not in line: return "",line
    sp=[];na=[]
    for x in sentences(line):
        if x.startswith("("):
            m=re.match(r"^\(([^)]*)\)\s*(.*)$",x)
            na.append("("+m.group(1)+")" if m else x)
            if m and m.group(2): sp.append(m.group(2))
        elif x in FIXED or NSTART.match(x): na.append(x)
        else: sp.append(x)
    return " ".join(sp).strip(), " ".join(na).strip()
ACT={"echoes":"Echoes (second-run reactions)","first_hours":"First hours after Pyre","act1_temple":"Act 1, the temple opening","onboarding":"Combat onboarding","hoarfrost":"The Ice Dungeon (Hoarfrost)","stormheart":"Stormheart (Volt)","shallows":"The Azure Shallows (Aqua)","ironroot":"Ironroot Cathedral (Thrum)","deep_warren":"The Deep Warren (Draw)","kings_tomb":"The First King's tomb (Dawnlight)","big_fights":"Big fights (Celestial, Cassius, Wade, priests)","main_beats":"Main quest fills","fight_lines":"Keeper and boss fight lines (data)","combat_barks":"Combat barks and companion callouts (data)","boss_fights":"Keeper fight intros","mid_hours":"Acts 2 to 3 connectors","late_hours":"Acts 4 to 5 connectors","embodiment":"Embodiment","rebirth":"New Game+ rebirth","prologue_act1":"Prologue and Act 1","act2":"Act 2","act3":"Act 3","act4":"Act 4","act5_epilogue":"Act 5 and Epilogue","side_quests":"City side quests","faction_lines":"Faction lines","street_events":"Street events","companion_banter":"Companion banter","labyrinths":"Labyrinths","kings_trials":"King's Trials","region_quests":"Region quests","cutscenes":"Cutscenes","rabbit_folk":"Rabbit Folk access","guarded_places":"Guarded places","act5_companions":"Act 5 companions","act5_endings":"Act 5 endings","shadow":"The Shadow path","romance":"Romance talks","homes":"Home-buying","companions":"Companion arcs","law_barks":"Law barks","boss_talk":"Boss talk","ambient":"Ambient chatter","kings_fingers":"The King's fingers","side_activities":"Side-activity quests","veiled_flame":"The Veiled Flame","act5_moon":"Act 5, the moon climb","labyrinth_finals":"Labyrinth finals","celestial":"The Celestial fight","city_chains":"City side-quest chains","raiders":"Raiders","region_chains":"Region side-quest chains","region_field":"Region chains in the field","romance_scenes":"Romance scenes","moon_halls":"The false moon's opening halls","ice_chains":"Ice Range chains and secret gaps","faction_kin":"The Verdant Kin line","shadow_flame":"The Shadow path and the Veiled Flame, grown out"}
V=collections.defaultdict(list); N=[]; P=[]
for f in sorted(glob.glob("*/*.json")):
    if "personal_steps" in f or "lore_texts" in f: continue
    folder,fn=f.split("/"); d=load(f); fid=fn[:-5]
    if "nodes" in d:
        for n in d["nodes"]:
            who=MERGE.get(n["who"],n["who"]); sp,na=split(who,n["line"],fid)
            if sp: V[who].append((folder,fid,n["id"],sp))
            if na: N.append((folder,fid,n["id"],who,na))
            for o in n.get("options",[]): P.append((folder,fid,n["id"],o["text"]))
    elif "shots" in d:
        for i,s in enumerate(d["shots"],1):
            if not s.get("line"): continue
            who=MERGE.get(s.get("who","(caption)"),s.get("who","(caption)"))
            sp,na=split(who,s["line"],fid)
            if sp: V[who].append((folder,fid,f"shot {i}",sp))
            if na: N.append((folder,fid,f"shot {i}",who,na))
            if s.get("answer"): V["Crowd"].append((folder,fid,f"shot {i} answer",s["answer"]))
import combat_voice   # spoken lines kept in encounters/*.json (barks, fight lines, companion callouts), 12/03
for folder,fid,nid,who,line,_ in combat_voice.rows():
    who=MERGE.get(who,who); V[who].append((folder,fid,nid,line))
def wc(rows,k): return sum(len(r[k].split()) for r in rows)
order=sorted(V,key=lambda w:-len(V[w]))
lines_total=sum(len(V[w]) for w in V); words_total=sum(wc(V[w],3) for w in V)
out=["POSITION Voice recording script v1 (Claude): OPTION, paper only. Not canon. Every spoken line in Claude's dialogue files and cutscenes, grouped by character, for casting and recording. Built by `Claude/scripts/voice.py` from `Claude/scripts/`; re-run it after any script change. All lines are placeholders until Luna rewrites them.","","# Voice recording script v1 (DRAFT)","",f"Claude · 2026-12-02. Asked for by the coordinator after the Story Bible v2.","","## Totals","",f"- **{len(V)} speaking roles, {lines_total} spoken lines, about {words_total} words.** At about 150 words a minute that is roughly {round(words_total/150)} minutes of finished audio before retakes.",f"- **Player choice lines:** {len(P)} option texts. They are listed separately at the end, for use only if the player is voiced.",f"- **Not recorded:** {len(N)} lines are narration, captions, gestures or writing on walls and doors (Wade's gestures, Echo scenes, plaques). They are listed at the end in case a narrator is used.","- **Wade Merrick** never speaks. Everything he does is a gesture (Oriid 12/05).","- **The Celestial** has no lines (Oriid: it does not notice the player).","","## How lines were sorted","","- A line counts as spoken when a character says it. Sentences that describe what someone does (\"He kneels...\") are cut out of the line and go to the narration list, even when the file gives them a speaker name. A line that mixes both is split: only the spoken part is recorded.","- Names are merged where the files use a short form (Katrina, Cassius, Aldric, Wade).","- `Household parent` lines are read by whichever of the four parents the player's household has, so each of Brin, Esen Pell, Rook Vane and Tovik Reed records them once.","- The sort is automatic. A few lines may land on the wrong side; the recording lead should skim the narration list.","","## Lines by character","","| Character | Lines | Words |","|---|---|---|"]
for w in order: out.append(f"| {w} | {len(V[w])} | {wc(V[w],3)} |")
for w in order:
    out+=["",f"### {w} ({len(V[w])} lines)","","| # | Where | Line |","|---|---|---|"]
    for i,(folder,fid,nid,line) in enumerate(V[w],1):
        out.append(f"| {i} | {ACT[folder]}: `{fid}` {nid} | {line.replace('|','/')} |")
out+=["","## Player choice lines (only if the player is voiced)","",f"{len(P)} option texts. Most are short replies.","","| # | Where | Line |","|---|---|---|"]
for i,(folder,fid,nid,t) in enumerate(P,1): out.append(f"| {i} | {ACT[folder]}: `{fid}` | {t.replace('|','/')} |")
out+=["","## Narration, captions and gestures (not recorded unless a narrator is used)","","| # | Where | Speaker in file | Line |","|---|---|---|---|"]
for i,(folder,fid,nid,who,line) in enumerate(N,1): out.append(f"| {i} | {ACT[folder]}: `{fid}` | {who} | {line.replace('|','/')} |")
md="\n".join(out)+"\n"
buf=io.StringIO(); cw=csv.writer(buf); cw.writerow(["character","line_no","folder","file","node","line"])
for w in order:
    for i,(folder,fid,nid,line) in enumerate(V[w],1): cw.writerow([w,i,folder,fid,nid,line])
for p in ["/home/user/oriid-s-obsidian-library/Claude/archive/Voice_recording_script_v1_OPTION.md","/mnt/project-files/v9-plan/Voice_recording_script_v1_OPTION.md"]: open(p,"w").write(md)
for p in ["/home/user/oriid-s-obsidian-library/Claude/scripts/voice_lines.csv","/mnt/project-files/v9-plan/voice_lines.csv"]: open(p,"w").write(buf.getvalue())
print(len(V),lines_total,words_total,len(P),len(N))
for w in order[:25]: print(len(V[w]),wc(V[w],3),w)
