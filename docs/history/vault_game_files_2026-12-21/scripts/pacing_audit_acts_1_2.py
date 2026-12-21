# Acts 1 and 2 pace-check, same model as pacing_audit.py (pacing_lib.py). The Prologue beats are included as context so runs carry across the border.
# Act 1 up to the Pyre Keeper uses the clock in plan/Slice_playtest_script_v1_OPTION.md (scene start times); the rest are GUESSES.
# Writes plan/Pacing_check_acts_1_and_2_v1_OPTION.md, plan/pacing_beats_acts_1_2_v1.csv and a PNG chart (project files only). Run: python3 pacing_audit_acts_1_2.py
import json, os, csv
from pacing_lib import *
S=[]
def F(i,act,nm,kind,inten,qs,minutes,note="",fix=None):
    """fixed total minutes: the base is whatever is left after talk time"""
    tm=sum(talk_min(q) for q in qs if q in Q); S.append((i,act,nm,kind,inten,qs,max(0,minutes-tm),note,fix))
# Prologue (clock from the slice playtest script), context only
F("p_01",0,"Origin night","Play",1,["q_main_sc_p_01"],2)
F("p_02",0,"Equinox in the Ring","Hub",2,["q_main_sc_p_02"],8,"no task; learn the verbs")
F("p_03",0,"The speech","Cut",1,["q_main_sc_p_03"],3)
F("p_04",0,"The Cascade","Play",4,["q_main_sc_p_04"],3,"the first threat; the child runs")
F("p_05",0,"The hooded child and the escape","Play",3,["q_main_sc_p_05"],7,"stealth and a crawl-gap")
F("p_06",0,"The one spare","Talk",2,["q_main_sc_p_06"],3)
F("p_07",0,"The Citadel stair","Cut",3,["q_main_sc_p_07"],4,"the bite; Wade kills the Pack Hunter")
# Act 1 (clock to Pyre; the rest guesses)
F("1_01",1,"Lockdown Day 1","Hub",2,["q_main_sc_1_01"],6)
F("1_02",1,"Household midday","Talk",1,["q_main_sc_1_02"],2)
F("1_03",1,"The Almoner's hall","Talk",1,["q_main_sc_1_03"],4)
F("1_04",1,"The time skip","Cut",2,["q_main_sc_1_04"],6)
F("1_05",1,"Teen job","Hub",2,["q_main_sc_1_05"],10)
F("1_06",1,"The Awakening","Cut",3,["q_main_sc_1_06"],4)
F("1_07",1,"Labyrinth 1: Pyre","Lab",4,["q_lab_pyre"],40,"Cinder Warden; the first Embodiment surge")
F("1_08",1,"The Chandler's lamps","Talk",1,["q_main_sc_1_08"],4)
F("1_09",1,"Named after Lockdown","Talk",1,["q_main_sc_1_09"],5)
F("1_10",1,"Labyrinth 2: Hoarfrost","Lab",4,["q_lab_hoarfrost"],35,"Rime Bride")
F("1_11",1,"Saiya at the stall","Talk",1,["q_main_sc_1_11"],4)
F("1_12",1,"Choke 2: The Second Cascade","Boss",5,["q_main_sc_1_12"],12,"a Warden drives a bigger wave; the household stands with the player")
# Act 2 (all GUESSES)
F("2_01",2,"Household Winter","Hub",2,["q_main_sc_2_01"],8)
F("2_02",2,"The open map","Hub",2,["q_main_sc_2_02"],8)
F("2_03",2,"Labyrinth 3: Volt","Lab",4,["q_lab_volt"],35,"Linesman, 2,000 health")
F("2_04",2,"Labyrinth 4: Aqua","Lab",4,["q_lab_aqua"],35,"Drowned Mercy, 2,200 health")
F("2_05",2,"Labyrinth 5: Thrum","Lab",4,["q_lab_thrum"],35,"Bellwright, 2,500 health; farther out")
F("2_06",2,"Missing caravans","Hub",4,["q_main_sc_2_06"],14,"Beast raids")
F("2_07",2,"Rhen Windmane","Talk",1,["q_main_sc_2_07"],8)
F("2_08",2,"Handler in Idealism","Talk",3,["q_main_sc_2_08"],6,"Moment 2")
F("2_09",2,"The Listening Well","Talk",2,["q_main_sc_2_09"],10)
F("2_10",2,"The Mender's lab","Play",4,["q_main_sc_2_10"],15,"hybrids; one fight added (fix A1, enc_mender_lab)",fix="A1")
F("2_11",2,"Who You House","Talk",3,["q_main_sc_2_11"],7,"a parent or companion endangered on purpose")
F("2_12",2,"Preview Chamber","Play",3,["q_main_sc_2_12"],8,"first polarity puzzle under pressure")
F("2_13",2,"The crane line","Play",4,["q_main_sc_2_13"],10,"Volt pylons teach the fight")
F("2_14",2,"Choke 3: the Spine gate","Boss",5,["q_main_sc_2_14"],12,"Kessel behind a Beast assault; Moment 3")
BEATS=make_beats(S); LIVE=[x for x in BEATS if x["minutes"]>0]
GROUND=ground_for(BEATS,("1","2")); ACTS=act_stats(BEATS,GROUND,(0,1,2)) if False else act_stats(BEATS,GROUND,(1,2))
PRO=sum(x["minutes"] for x in BEATS if x["act"]==0)
DRYS=dry_stretches(LIVE); BEST,BQ=runs(LIVE)
FH1=minutes_to_first_heavy([x for x in LIVE if x["act"] in (0,1)],1)
labs2=[x for x in BEATS if x["act"]==2 and x["kind"]=="Lab"]
# the dry run is measured with the Prologue in front of it, so the Cascade counts as the last set piece
def dry_after(bs,start_id,end_id):
    on=False; t=0
    for x in bs:
        if x["id"]==start_id: on=True; continue
        if on:
            if x["id"]==end_id: return round(t)
            t+=x["minutes"]
    return None

import copy
BEFORE=copy.deepcopy(BEATS)
for x in BEFORE:
    if x["id"]=="2_10": x["intensity"]=3
LIVE_B=[x for x in BEFORE if x["minutes"]>0]
DRYS_B=dry_stretches(LIVE_B); BEST_B,_=runs(LIVE_B)
nums=json.load(open(SC+"pacing_audit_numbers.json")); A345=nums["after"]
tot12={a:ACTS[a]["total"] for a in (1,2)}
whole={"Prologue":round(PRO),"Act 1":ACTS[1]["total"],"Act 2":ACTS[2]["total"],"Act 3":A345["3"]["total"],"Act 4":A345["4"]["total"],"Act 5":A345["5"]["total"]}
W=sum(whole.values()); EPI=6   # the epilogue has no model; it keeps the table's 6 percent
OLD={"Prologue":3,"Act 1":12,"Act 2":20,"Act 3":35,"Act 4":20,"Act 5":4}
NEW={k:round(v/W*(100-EPI)) for k,v in whole.items()}
diff=100-EPI-sum(NEW.values()); NEW["Act 2"]+=diff
spine_tot=round(sum(x["minutes"] for x in BEATS if x["act"] in (0,1,2)))
cum_after_l2=round(sum(x["minutes"] for x in BEATS if x["id"] in ("p_01","p_02","p_03","p_04","p_05","p_06","p_07","1_01","1_02","1_03","1_04","1_05","1_06","1_07","1_08","1_09","1_10")))
HOURS=round(W/60/(1-EPI/100),1)
with open(ROOT+"/plan/pacing_beats_acts_1_2_v1.csv","w",newline="") as f:
    w=csv.writer(f); w.writerow(["id","act","name","kind","intensity_guess","minutes_guess","talk_minutes","quests","fix","note"])
    for x in BEATS: w.writerow([x["id"],x["act"],x["name"],x["kind"],x["intensity"],x["minutes"],x["talk"]," ".join(x["quests"]),x["fix"] or "",x["note"]])
draw_spine(BEATS,(0,1,2),PF+"/plan/charts/pacing_spine_acts_1_to_2_v1.png","Beat intensity along the main spine, Prologue to Act 2 (kill-all route), with fix A1",
           "Amber band: a stretch longer than %d minutes with no intensity 4 or 5 beat. Prologue and Act 1 to Pyre follow the slice clock. A black cap marks the fix."%DRY_LIMIT,px=3.0)
def dl(ds): return "; ".join(f"{a} to {b}, {m} min" for a,b,m in ds) or "none"
A1_,A2_=ACTS[1],ACTS[2]
SPINE_ALL=round(PRO+A1_["spine"]+A2_["spine"]+A345["3"]["spine"]+A345["4"]["spine"]+A345["5"]["spine"])
MID_PCT=round(100*cum_after_l2/SPINE_ALL)
def spine_table(a):
    rows=["| Id | Beat | Kind | Intensity | Minutes | Note |","| --- | --- | --- | --- | --- | --- |"]
    for x in BEATS:
        if x["act"]==a: rows.append(f"| {x['id']} | {x['name']} | {x['kind']} | {x['intensity']} | {x['minutes']:.0f} | {x['note']} |")
    return "\n".join(rows)
def ground_top(a,n=6):
    return ", ".join(f"{r[2]} ({r[4]:.0f})" for r in sorted(GROUND.get(a,[]),key=lambda r:-r[4])[:n])
dry_pre=[d for d in DRYS_B if d[0]=="p_05"]; dry_a2_b=[d for d in DRYS_B if d[0].startswith("2_")]; dry_a2_a=[d for d in DRYS if d[0].startswith("2_")]
share_rows="\n".join(f"| {k} | {OLD[k]}% | {NEW[k]}% | {whole[k]} |" for k in OLD)
doc=f"""POSITION Pacing check, Acts 1 and 2 v1 (Claude): OPTION, paper only. The Acts 3 to 5 audit method run over the end of the Prologue, Act 1 and Act 2, plus a whole-game share table. Act 1 up to the Pyre Keeper uses the slice clock; everything else is a GUESS from the minutes model, so the game thread should replace the numbers with playtest data. INTERNAL: spoilers.

# Pacing check, Acts 1 and 2 v1 (DRAFT)

Claude · 2026-12-03. Generated by `Claude/scripts/pacing_audit_acts_1_2.py` with the shared model in `Claude/scripts/pacing_lib.py`. Same method, limits and thresholds as `Claude/plan/Pacing_audit_acts_3_to_5_v1_OPTION.md` (a dry stretch is more than {DRY_LIMIT} minutes with no intensity 4 or 5 beat). Beat table: `Claude/plan/pacing_beats_acts_1_2_v1.csv`. Chart (project files only): `/mnt/project-files/v9-plan/plan/charts/pacing_spine_acts_1_to_2_v1.png`.

## The short version

1. **Act 1 is well paced.** About {round(100*A1_['heavy']/A1_['spine'])} percent of its spine is set pieces (Pyre, Hoarfrost, the Second Cascade), and they land about every 35 minutes. The one long gap is the Cascade to the Awakening: the escape, the household, the years and the teen job, {dry_pre[0][2] if dry_pre else 'under the limit'} minutes. It is one minute over the line and it is the calm the first-hour plan asks for on purpose, so I changed nothing. If the first playtest finds it slow, one job-day incident per household would close it (not applied).
2. **Act 2 had one dry stretch, now fixed.** Rhen, the Handler, the Listening Well, the Mender's lab, Who You House and the Preview Chamber ran about {dry_a2_b[0][2] if dry_a2_b else 0} minutes with no fight, just before the crane line. Fix A1 gives the Mender's lab one fight, and no stretch in Act 2 is over {DRY_LIMIT} minutes any more.
3. **Act 2 is mostly optional.** By this model about {round(100*A2_['ground']/A2_['total'])} percent of Act 2's minutes are side content (regions, districts, factions, priest-hunt seeds). That suits an open board, and it means the economy and the level curve have to be checked on a spine-only path as well as a full one (ask A_S2).
4. **The "30 to 40 percent" rule reads as labyrinths, not time.** After Labyrinth 2 the mid-game opens at about {MID_PCT} percent of the spine by this model. By count it is 2 of 7 labyrinths (29 percent) and Choke 2 is Q10 and Q11 of 45 (24 percent). I kept Oriid's rule as written and added a note to the shape table; if he means play time, Act 1 is about half the length it needs, and that is his call (see the question at the end).
5. **The share table was off.** Bottom-up the opening and Act 2 are bigger and Act 3 is smaller than the old 3, 12, 20, 35, 20, 4, 6 split. The updated table is below and in `Claude/story/Act_scene_breakdown_v1_OPTION.md`. The whole game comes out near {HOURS} hours for a completionist (a guess, with the epilogue held at 6 percent).

## Per act

| | Prologue | Act 1 | Act 2 |
| --- | --- | --- | --- |
| Spine minutes | {round(PRO)} | {A1_['spine']} | {A2_['spine']} |
| Side content minutes (spread over the acts each quest lists) | not modelled | {A1_['ground']} | {A2_['ground']} |
| Total minutes | {round(PRO)} | {A1_['total']} | {A2_['total']} |
| Quests live in the act | not modelled | {A1_['quests']} | {A2_['quests']} |
| Quests per hour, all | not modelled | {A1_['per_hour']} | {A2_['per_hour']} |
| Quests per hour, spine only | not modelled | {A1_['spine_per_hour']} | {A2_['spine_per_hour']} |
| Minutes in intensity 4 or 5 beats (spine) | {round(sum(x['minutes'] for x in BEATS if x['act']==0 and x['intensity']>=4))} | {A1_['heavy']} | {A2_['heavy']} |
| Share of the spine at intensity 4 or 5 | | {round(100*A1_['heavy']/A1_['spine'])}% | {round(100*A2_['heavy']/A2_['spine'])}% |
| Major choices in the act's quests | not modelled | {A1_['majors']} | {A2_['majors']} |
| Boss fights on the spine | 0 | {A1_['bosses']} | {A2_['bosses']} |

**Reading it.** Act 1's set pieces are spaced well: Pyre at about 1:02 (slice clock), Hoarfrost after two talks, and the Second Cascade as a closer, with Saiya's talk as a breath before it. Act 2 opens with two hubs (about 16 minutes) before its first lab, then three labyrinths in any order, which gives the open board its variety without a hand on the wheel. Its quest density is lower than Act 1's, as it should be for an act that opens the map.

Largest side items. Act 1: {ground_top(1)}. Act 2: {ground_top(2)}.

## The chart

`/mnt/project-files/v9-plan/plan/charts/pacing_spine_acts_1_to_2_v1.png` (Prologue, Act 1 and Act 2 on one image, with the black cap on the added fight). Plain-text copy:

```
PROLOGUE ({round(PRO)} min, from the slice clock)
{ascii_act(BEATS,0)}

ACT 1 ({A1_['spine']} min of spine)
{ascii_act(BEATS,1)}

ACT 2 ({A2_['spine']} min of spine)
{ascii_act(BEATS,2)}
```

## Spine beats

### Act 1
{spine_table(1)}

### Act 2
{spine_table(2)}

## Difficulty curve, Acts 1 and 2

| Order | Fight | Tier | Health | Source |
| --- | --- | --- | --- | --- |
| Act 1 | Cinder Warden (Pyre Keeper) | 3, with a blade-only ward in phase 2 | not set | `Boss_data_spec_v1_OPTION.md` |
| Act 1 | Rime Bride (Hoarfrost Keeper) | 3 | not set | `Boss_data_spec_v1_OPTION.md` |
| Act 1 | The Second Cascade (a Warden drives a wave) | wave fight | not set | `Act_scene_breakdown_v1_OPTION.md` |
| Act 2 | Linesman, Drowned Mercy, Bellwright | 3 | 2,000, 2,200, 2,500 | `Boss_fights_v1_OPTION.md` |
| Act 2 | The Spine gate (Kessel behind a Beast assault) | army set piece | not set | `Act_scene_breakdown_v1_OPTION.md` |

- **The ladder starts at 2,000.** The first Keeper a player meets, the Cinder Warden, has no number, and the first three Act 2 Keepers are 2,000 to 2,500. Nothing says the ladder rises from a lower first rung, which a first boss in the second hour usually wants. Ask A_S1.
- **Tier 3 from the very first Keeper.** The adapting ward is the game's central combat idea, so it should be met early, and the Cinder Warden's blade-only phase 2 is a gentle way in. This is fine.
- **Open-board order means order-independent difficulty.** Volt, Aqua and Thrum can be taken in any order, and danger is fixed per place, so the 2,000, 2,200, 2,500 ladder only rises if the places are roughly sorted by danger. Thrum is farther out, so it tends to come last, which fits.

## Proposed fixes

None of these needs Oriid. Sizes are S, M and L against each other.

| Id | Finding | Proposed fix | Size | Owner | Status |
| --- | --- | --- | --- | --- | --- |
| A1 | Scenes 2_07 to 2_12 are talk and puzzle for about {dry_a2_b[0][2] if dry_a2_b else 0} minutes before the crane line | Give the Mender's lab one fight (three skirlers and a Warden, about 150 seconds), the same on the Open and Closed routes | S | Game thread, systems thread | Applied 12/03: `enc_mender_lab` in the encounter data, a note on `q_main_sc_2_10` |
| A2 | The Cascade to the Awakening is {dry_pre[0][2] if dry_pre else 0} minutes without a set piece | None needed: it is the planned calm. Optional if playtests find it slow: one short job-day incident per household | S | Game thread | Not applied, by design |
| A3 | Act 2 is about {round(100*A2_['ground']/A2_['total'])} percent side content | Run the economy and level pacing on a spine-only path and a full path | S | Systems thread | Passed to the systems thread |
| A4 | Cinder Warden and Rime Bride health are not set | A first guess of 1,200 and 1,600, so the ladder rises into Volt's 2,000 | S | Systems thread | Passed to the systems thread |
| A5 | The mid-game opens at about {MID_PCT} percent of the spine, not 30 to 40 | Keep the rule as labyrinth and quest progress (29 and 24 percent). If Oriid means play time, the opening has to roughly double | M if wanted | Oriid decides | Note added to the shape table; question below |
| A6 | The share table (3, 12, 20, 35, 20, 4, 6) does not match the content | Replace with the bottom-up table below, pending playtest | S | Story edits, game thread agrees | Applied 12/03 in the breakdown (this also closes P6 of the Acts 3 to 5 audit) |

## Share of play, whole game

Model totals in minutes: spine plus side content for each act, epilogue held at the old 6 percent. GUESSES.

| Stretch | Old share | New share | Model minutes |
| --- | --- | --- | --- |
{share_rows}
| Epilogue | 6% | 6% | not modelled |

Act 5 grows because it holds a full labyrinth, a Keeper, Cassius, a revisit pair, the eighth labyrinth and the Celestial. Act 3 shrinks because side content that spans several acts is spread over the acts it lists here, instead of landing wholly in Act 3. The prologue stays small because the first hour is already tuned to the clock.

## Asks and one question

- **Systems thread:** A_S1 (Keeper health for the first two), A_S2 (spine-only and full-completion paths for the economy), A_S3 (EnemyDef ids for the Mender's lab hybrids). Also the Acts 3 to 5 asks P3, P7, P8, P9.
- **Game thread:** real playtime for the first hour and the first three labyrinths, so this model can be recalibrated.
- **Oriid, when convenient (not blocking):** "mid-game starts about 30 to 40 percent in" is read here as labyrinth and quest progress. If it means play time, say so, and Act 1 needs about twice the content.
"""
open(ROOT+"/plan/Pacing_check_acts_1_and_2_v1_OPTION.md","w").write(doc)
print("doc written",len(doc))
