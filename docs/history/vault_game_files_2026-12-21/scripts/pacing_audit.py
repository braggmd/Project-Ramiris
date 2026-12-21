# Acts 3 to 5 pacing audit. Reads the quest files, the main route and the dialogue files, applies the GUESS minutes model in pacing_lib.py,
# and writes plan/Pacing_audit_acts_3_to_5_v1_OPTION.md, plan/pacing_beats_v1.csv and the PNG charts (project files only).
# The v1 audit is the beats without a fix tag. Beats tagged with a fix (P1, P2, P4) are the story-side fixes applied 2026-12-03 and give the "after" figures.
# Run: python3 pacing_audit.py
import json, os, csv, collections
from pacing_lib import *

S=[]
def b(*a,fix=None): S.append(tuple(a)+(fix,))
b("3_01",3,"Open cells and the Warren key","Hub",2,["q_main_sc_3_01"],12,"")
b("3_02",3,"The three vaults","Play",3,["q_main_sc_3_02"],30,"three vault steps (fix P10)")
b("3_03s",3,"Road scouts to Kaelin","Play",4,[],3,"Cult scout squad, 3 cultists, no ward (fix P1)",fix="P1")
b("3_03",3,"Kaelin Windreed","Talk",1,["q_main_sc_3_03"],6,"")
b("3_04s",3,"Road scouts to Lirael","Play",4,[],3,"Cult scout squad, 3 cultists, no ward (fix P1)",fix="P1")
b("3_04",3,"Lirael Mossvein","Talk",1,["q_main_sc_3_04"],6,"")
b("3_05",3,"Saiya's clock","Hub",2,["q_main_sc_3_05"],10,"")
b("3_06e",3,"Frostshatter climb patrol","Play",4,[],2,"a Cult patrol on the only climb, no ward (fix P12)",fix="P12")
b("3_06",3,"Frostshatter and the Warrenkin","Play",3,["q_main_sc_3_06"],25,"the farthest trip")
b("3_07",3,"Labyrinth 6: Draw","Lab",3,["q_lab_draw"],35,"the Last Listener is not a fight (tier 0)")
for k,(h,nm) in enumerate([("almoner","Almoner"),("shepherd","Shepherd"),("mender","Mender"),("reader","Reader"),("chandler","Chandler")]):
    b(f"3_08{'abcde'[k]}",3,f"Hunt: {nm}","Boss",5,["q_hunt_"+h],18,"tier 3 adapting ward; order is the player's")
b("3_09",3,"The truth in pieces","Talk",1,["q_main_sc_3_09"],6,"")
b("3_10",3,"The companion oaths","Talk",1,["q_main_sc_3_10"],4,"")
b("3_11",3,"Lattice quests (pointer)","Hub",2,["q_main_sc_3_11"],20,"no talk files of its own; the content is the district quests")
b("3_12",3,"Wade's thread","Talk",2,["q_main_sc_3_12"],8,"must land before the bell")
b("3_13p",3,"The bell plaza push","Play",4,[],4,"three waves, no ward foes, the Bell-keeper behind the rope (fix P2)",fix="P2")
b("3_13",3,"Pull the Lever (the Vow)","Talk",3,["q_main_sc_3_13"],6,"the Vow now lands after a held fight")
b("4_01",4,"The counter starts","Cut",2,["q_main_sc_4_01"],3,"")
b("4_02",4,"District Price","Hub",2,["q_main_sc_4_02"],15,"")
b("4_03",4,"Leader hunts (only priests still alive)","Boss",5,["q_main_sc_4_03"],0,"0 min on the kill-all route; about 36 min if two priests live")
b("4_04",4,"Unknown Pressure","Hub",3,["q_main_sc_4_04"],15,"the infection enemy spreads")
b("4_05",4,"The edge Moment","Talk",3,["q_main_sc_4_05"],5,"")
b("4_06",4,"Choke 4: Seal Break","Boss",5,["q_main_sc_4_06"],12,"Wade, tier 2, 2,000 health, fixed ward")
b("4_07",4,"Overtime","Play",4,["q_main_sc_4_07"],12,"only if every priest but Cassius is dead")
b("4_08",4,"The late key","Cut",2,["q_main_sc_4_08"],3,"")
for lab,nm in [("pyre","Pyre"),("hoarfrost","Hoarfrost"),("volt","Volt"),("aqua","Aqua"),("thrum","Thrum"),("draw","Draw")]:
    b(f"4_09{lab[0]}t",4,f"King's Trial: {nm}","Trial",4,["q_trial_"+lab],12,"Keeper re-fought at full ward; one changed room (fix P4)")
    b(f"4_09{lab[0]}o",4,f"Second door: {nm}","Trial",2,["q_own_"+lab],10,"personal step built from the save")
    if lab=="volt": b("4_09s1",4,"Between the doors: the bell","Talk",1,["q_main_sc_4_09a"],2,"spacer A; opens the second wave (fix P4)",fix="P4")
    if lab=="draw": b("4_09s2",4,"Between the doors: the last one","Talk",1,["q_main_sc_4_09b"],2,"spacer B; names the tomb (fix P4)",fix="P4")
b("5_01",5,"Labyrinth 7: Dawnlight","Lab",4,["q_lab_dawnlight"],40,"King's Shadow, 3,000 health")
b("5_01x",5,"Trial and second door: Dawnlight","Trial",3,["q_trial_dawnlight","q_own_dawnlight"],22,"optional for the story, needed for the Best ending; never a gate (fix P5)")
b("5_02",5,"The door (Cassius)","Boss",5,["q_main_sc_5_02"],12,"4,500 health plus 150 per living priest")
b("5_03",5,"The accounts","Cut",1,["q_main_sc_5_03"],5,"")
b("5_04",5,"The eighth labyrinth (the prison)","Play",3,["q_main_sc_5_04"],12,"two or three rooms")
b("5_05",5,"Ascend or Bind (the Celestial)","Boss",5,["q_main_sc_5_05"],20,"three tiers")

AFTER=make_beats(S)                                   # with the fixes
beats=[x for x in AFTER if not x["fix"]]              # the v1 audit
ground=ground_for(beats,("3","4","5"))                # the same side content either way
acts=act_stats(beats,ground,(3,4,5)); acts_after=act_stats(AFTER,ground,(3,4,5))
tot=sum(v["total"] for v in acts.values())
STATED={3:35,4:20,5:4}; st=sum(STATED.values())
LIVE=[x for x in beats if x["minutes"]>0]; LIVE_A=[x for x in AFTER if x["minutes"]>0]
BEST,BQ=runs(LIVE); BEST_A,BQ_A=runs(LIVE_A)
DRYS=dry_stretches(LIVE); DRYS_A=dry_stretches(LIVE_A)

# ---- csv
os.makedirs(ROOT+"/plan",exist_ok=True)
with open(ROOT+"/plan/pacing_beats_v1.csv","w",newline="") as f:
    w=csv.writer(f); w.writerow(["id","act","name","kind","intensity_guess","minutes_guess","talk_minutes","quests","fix","note"])
    for x in AFTER: w.writerow([x["id"],x["act"],x["name"],x["kind"],x["intensity"],x["minutes"],x["talk"]," ".join(x["quests"]),x["fix"] or "",x["note"]])

# ---- charts
draw_spine(beats,(3,4,5),PF+"/plan/charts/pacing_spine_acts_3_to_5_v1.png","Beat intensity along the main spine, Acts 3 to 5 (kill-all route), before the fixes",
           "Amber band: a stretch longer than %d minutes with no intensity 4 or 5 beat. Bracket: the stretch after the Seal Break."%DRY_LIMIT,
           bracket=(4,"4_07","After the Seal Break: %d min, 12 revisits of six cleared labyrinths (trial, then second door)"),hide_label_prefix=("4_09",))
draw_spine(AFTER,(3,4,5),PF+"/plan/charts/pacing_spine_acts_3_to_5_after_fixes_v1.png","Beat intensity along the main spine, Acts 3 to 5, after the story-side fixes",
           "Amber band: a stretch longer than %d minutes with no intensity 4 or 5 beat. A black cap marks a beat added by a fix (P1 scouts, P2 bell push, P4 spacers)."%DRY_LIMIT,
           bracket=(4,"4_07","After the Seal Break: %d min, now in two waves of three with a breath between"),hide_label_prefix=("4_09",))

# ---- boss ladder chart
LAD=[("Linesman (Volt keeper)","Act 2",2000,3,False),("Drowned Mercy (Aqua keeper)","Act 2",2200,3,False),("Bellwright (Thrum keeper)","Act 2",2500,3,False),
     ("Five priest hunts (health not set in the spec)","Act 3",None,3,False),
     ("Wade, Seal Break","Act 4",2000,2,False),("King's Trials, six (keepers again)","Act 4",None,3,False),
     ("King's Shadow (Dawnlight keeper)","Act 5",3000,3,False),("Cassius, base (plus 150 per living priest)","Act 5",4500,3,False),
     ("Celestial tier 2, the sky","Act 5",9000,3,True),("Celestial tier 3, the land","Act 5",6000,3,True)]
H2=140+len(LAD)*46+30; W2=1500
im2=Image.new("RGB",(W2,H2),BG); d2=ImageDraw.Draw(im2)
d2.text((60,24),"Boss health along the story, with ward tier",font=font(22,True),fill=INK)
d2.text((60,56),"Violet is a tier 3 adapting ward, orange is tier 2 with a fixed ward. Hollow bars are GUESSES in the boss file. Grey rows have no number in the spec.",font=font(13),fill=INK2)
X0=470; SCL=(W2-X0-120)/9500
for i,(nm,ac,hp,tier,guess) in enumerate(LAD):
    y=110+i*46
    d2.text((60,y+6),nm,font=font(14),fill=INK); d2.text((X0-60,y+6),ac,font=font(12),fill=INK2)
    if hp:
        c="#f47230" if tier==2 else "#6a4ce2"
        if guess: d2.rectangle([X0,y+2,X0+hp*SCL,y+30],outline=c,width=3)
        else: d2.rectangle([X0,y+2,X0+hp*SCL,y+30],fill=c)
        d2.text((X0+hp*SCL+8,y+7),f"{hp:,}"+(" (guess)" if guess else ""),font=font(13),fill=INK)
    else:
        d2.rectangle([X0,y+2,X0+60,y+30],fill="#e5e5e5"); d2.text((X0+70,y+7),"not set",font=font(13),fill=INK2)
im2.save(PF+"/plan/charts/boss_health_ladder_v1.png")
def ascii_after(a): return ascii_act(AFTER,a)

# ---- the document
post=[x for x in beats if x["act"]==4 and (x["id"] in ("4_07","4_08") or x["id"].startswith("4_09"))]
POST_MIN=round(sum(x["minutes"] for x in post)); PRE_MIN=round(sum(x["minutes"] for x in beats if x["act"]==4 and x not in post))
A3,A4,A5=acts[3],acts[4],acts[5]
def pct(a): return round(100*acts[a]["total"]/tot)
def stated(a): return round(100*STATED[a]/st)
def spine_table(a):
    rows=["| Id | Beat | Kind | Intensity | Minutes | Note |","| --- | --- | --- | --- | --- | --- |"]
    for x in beats:
        if x["act"]==a and not x["id"].startswith("4_09") or (a==4 and x["id"] in ("4_09pt","4_09po")):
            nm=x["name"] if not (a==4 and x["id"].startswith("4_09")) else x["name"]+" (x6 labyrinths, same shape)"
            rows.append(f"| {x['id']} | {nm} | {x['kind']} | {x['intensity']} | {x['minutes']:.0f} | {x['note']} |")
    return "\n".join(rows)
def ground_top(a,n=6):
    g=sorted(ground.get(a,[]),key=lambda r:-r[4])[:n]
    return ", ".join(f"{r[2]} ({r[4]:.0f})" for r in g)
def revisit_runs(bs):
    runs_=[]; cur=0
    for x in bs:
        if x["act"]==4 and x["id"].startswith("4_09") and x["kind"]!="Talk": cur+=x["minutes"]
        elif x["act"]==4 and x["id"].startswith("4_09"):
            if cur: runs_.append(round(cur)); cur=0
    if cur: runs_.append(round(cur))
    return runs_
RV=revisit_runs(LIVE); RV_A=revisit_runs(LIVE_A)
FH=minutes_to_first_heavy(LIVE,3); FH_A=minutes_to_first_heavy(LIVE_A,3)
def last_dry(ds,end_prefix="4_0"):
    c=[d for d in ds if d[0].startswith("3_09") or d[0].startswith("3_1")]
    return c[-1][2] if c else 0
D1=last_dry(DRYS); D1A=last_dry(DRYS_A)
AA=acts_after
def dl(ds): return "; ".join(f"{a} to {b}, {m} min" for a,b,m in ds) or "none"
AFTER_SEC=f"""## After the story-side fixes (applied 2026-12-03)

The same model with the new beats in. Beats added by a fix are in `Claude/plan/pacing_beats_v1.csv` with a `fix` column, and charted in `/mnt/project-files/v9-plan/plan/charts/pacing_spine_acts_3_to_5_after_fixes_v1.png` (a black cap marks an added beat).

| Measure | Before | After |
| --- | --- | --- |
| Act 3: minutes to the first intensity 4 or 5 beat | {FH} | {FH_A} |
| Act 3 closing stretch before the Seal Break with no set piece | {D1} min | {D1A} min |
| Dry stretches over {DRY_LIMIT} minutes on the spine | {dl(DRYS)} | {dl(DRYS_A)} |
| Longest run of second-pass revisits with no breath | {max(RV)} min | {max(RV_A)} min |
| Act 3 spine minutes | {A3['spine']} | {AA[3]['spine']} |
| Act 4 spine minutes | {A4['spine']} | {AA[4]['spine']} |
| Share of the spine at intensity 4 or 5, Act 3 | {round(100*A3['heavy']/A3['spine'])}% | {round(100*AA[3]['heavy']/AA[3]['spine'])}% |
| Share of the spine at intensity 4 or 5, Act 4 | {round(100*A4['heavy']/A4['spine'])}% | {round(100*AA[4]['heavy']/AA[4]['spine'])}% |

What the fixes do and do not change. The two scout fights and the bell push take the first set piece in Act 3 from the second hour to the first, and give the act a fight at its close. The spacers split the revisits into two waves of three with a short scene between them. They do not shorten the second pass: it is still about {POST_MIN} minutes after the Seal Break, because the Best ending still needs every Trial. The stretch between the last priest hunt and the plaza push is still about 45 minutes of talk and hubs, just under the limit, and a player who orders Act 3 their own way can still make a long quiet run; the nudge (P1) from the systems thread is the cure for that. Not yet addressed: the Seal Break's mechanics (P3), the unset priest and Trial health (P7, P8), the Act 5 income row (P9), and the share table (P6).

"""
doc=f"""POSITION Pacing audit, Acts 3 to 5 v1 (Claude): OPTION, paper only. A bottom-up estimate of how Acts 3 to 5 feel to play, built from the quest files, the main route and the boss spec. Every minute and intensity number is a GUESS from a model written here, so the game thread should replace them with playtest data when the slice and Act 2 are playable. INTERNAL: spoilers.

# Pacing audit, Acts 3 to 5 v1 (DRAFT)

Claude · 2026-12-03. Generated by `Claude/scripts/pacing_audit.py` from `Claude/scripts/quests/*.json` (145 quests), `Claude/scripts/routes/main.json` (the kill-all, Lantern-road route), the dialogue files, `Claude/story/Act_scene_breakdown_v1_OPTION.md`, `Claude/systems/Boss_data_spec_v1_OPTION.md`, `Claude/systems/Boss_fights_v1_OPTION.md` and `Claude/systems/Economy_and_crafting_numbers_v1_OPTION.md`. Rerun it after quests or talks change. Beat table: `Claude/plan/pacing_beats_v1.csv`. Charts (project files only): `/mnt/project-files/v9-plan/plan/charts/pacing_spine_acts_3_to_5_v1.png` and `/mnt/project-files/v9-plan/plan/charts/boss_health_ladder_v1.png`.

## The short version

1. **Act 3 opens quiet.** On the table's order, the first intensity 4 or 5 beat comes about {round(BEST[0])} minutes in: hubs, the three vaults, two recruit talks, Saiya's clock, Frostshatter, and a Draw labyrinth that ends without a fight. Act 3 is an open board, so a player can reorder it, but nothing in the data nudges them to.
2. **Act 3 closes quiet too, and it runs into Act 4.** From the last priest hunt to the Seal Break there are about {DRYS[-1][2]} minutes with no set piece (the truth in pieces, the oaths, the lattice pointer, Wade's thread, the Vow, the counter starting, District Price, Unknown Pressure, the edge Moment). The act ends on a choice at the bell, with no fight.
3. **Act 4 puts its climax early and its longest stretch after it.** The Seal Break comes after about {PRE_MIN} minutes of Act 4. Then come {POST_MIN} minutes of Overtime, the late key and twelve revisits of six cleared labyrinths (six King's Trials and six second doors). That is {round(100*POST_MIN/A4['spine'])} percent of Act 4's spine after its high point.
4. **The Seal Break is mechanically the lightest fight in the middle of the game.** Wade is tier 2 with a fixed ward and 2,000 health. Every priest hunt before him and every Keeper is tier 3 with an adapting ward.
5. **Act 5 is bigger than the share table says.** The table gives Act 5 4 percent of play. Bottom-up it comes out near {pct(5)} percent of Acts 3 to 5 against the table's {stated(5)} percent. It holds a full labyrinth with a Keeper, Cassius, a revisit pair, an eighth labyrinth and a three-tier Celestial.
6. **Several numbers the curve needs are not set yet:** priest health, King's Trial health, and Act 5 income. See the fixes and the asks at the end.

## How the estimate works (all GUESSES)

- **Minutes per beat** = a base for its kind (hub 10 to 20, vault trio 30, labyrinth 35 to 40, priest hunt 18, boss 12 to 20, King's Trial 12, second door 10, cutscene 3 to 5) plus talk time. Talk time is the node count of the quest's talk files at {SEC_PER_NODE} seconds a node, capped at {TALK_CAP} minutes.
- **Intensity, 1 to 5:** 1 a quiet talk, 2 a hub or travel, 3 a puzzle, a skirmish or a big choice, 4 a combat set piece or full Keeper revisit, 5 a boss or climax.
- **Dry stretch:** more than {DRY_LIMIT} minutes with no intensity 4 or 5 beat. **Quiet run:** consecutive beats at intensity {QUIET} or lower.
- **Side content (ground)** is every route quest that is not on the spine. A quest listed for several acts is spread evenly over them, so a faction line listed for Acts 1 to 4 puts a quarter of its minutes in each. Ground is treated as light content with a few fights inside region chains; it can fill a dry stretch with talk and errands but rarely with set pieces.
- **Route:** the kill-all, Lantern-road route. Its Act 4 leader hunts are empty because no priest lives, and Overtime plays. A route where two priests live swaps Overtime (12 min) for about 36 minutes of timed hunts, so it has the better Act 4.
- **Act 3 order** is the player's. The table uses the route's order; the dry-stretch finding is that nothing steers them off a quiet order.

## Per act

| | Act 3 | Act 4 | Act 5 |
| --- | --- | --- | --- |
| Spine minutes | {A3['spine']} | {A4['spine']} | {A5['spine']} |
| Side content minutes (spread) | {A3['ground']} | {A4['ground']} | {A5['ground']} |
| Total minutes | {A3['total']} | {A4['total']} | {A5['total']} |
| Share of Acts 3 to 5 (bottom-up) | {pct(3)}% | {pct(4)}% | {pct(5)}% |
| Share of Acts 3 to 5 (table: 35, 20, 4) | {stated(3)}% | {stated(4)}% | {stated(5)}% |
| Quests live in the act (spine plus spread side) | {A3['quests']} | {A4['quests']} | {A5['quests']} |
| Quests per hour, all | {A3['per_hour']} | {A4['per_hour']} | {A5['per_hour']} |
| Quests per hour, spine only | {A3['spine_per_hour']} | {A4['spine_per_hour']} | {A5['spine_per_hour']} |
| Minutes in intensity 4 or 5 beats (spine) | {A3['heavy']} | {A4['heavy']} | {A5['heavy']} |
| Share of the spine at intensity 4 or 5 | {round(100*A3['heavy']/A3['spine'])}% | {round(100*A4['heavy']/A4['spine'])}% | {round(100*A5['heavy']/A5['spine'])}% |
| Major choices in the act's quests | {A3['majors']} | {A4['majors']} | {A5['majors']} |
| Boss fights on the kill-all spine | {A3['bosses']} | {A4['bosses']} | {A5['bosses']} |

**Reading it.** Act 3 is long and talk-heavy: about {round(100*A3['heavy']/A3['spine'])} percent of its spine is set pieces, and the five priest hunts carry all of it. Act 4 has the densest quest flow and the most combat time, but nearly all the combat sits after its climax, in revisits. Act 5 is short in minutes and heavy in intensity, which suits it, but it is roughly twice the size the table implies. Major choices cluster in Act 3 and thin out: Acts 4 and 5 hold few of the quest-tagged choices (the ending itself is an act in a room rather than a tagged choice, which is correct but makes the count look low). The side counts include faction choices spread over their listed acts.

Largest side-content items by estimated minutes in each act. Act 3: {ground_top(3)}. Act 4: {ground_top(4)}. Act 5: {ground_top(5,4)}. Region and faction lines are where Acts 3 and 4 get most of their non-spine fights.

## The chart

Spine only, by beat (project files): `/mnt/project-files/v9-plan/plan/charts/pacing_spine_acts_3_to_5_v1.png`. A plain-text copy, with `#` marks for intensity:

```
ACT 3 ({A3['spine']} min of spine)
{ascii_act(beats,3)}

ACT 4 ({A4['spine']} min of spine; the 4_09 pairs repeat six times)
{ascii_act(beats,4,('4_09h','4_09v','4_09a','4_09t','4_09d'))}

ACT 5 ({A5['spine']} min of spine)
{ascii_act(beats,5)}
```

## Spine beats

### Act 3
{spine_table(3)}

### Act 4
{spine_table(4)}

### Act 5
{spine_table(5)}

## Difficulty curve of the story beats

Boss health along the story is in `/mnt/project-files/v9-plan/plan/charts/boss_health_ladder_v1.png`. What the specs give us:

| Order | Fight | Tier | Health | Source |
| --- | --- | --- | --- | --- |
| Act 2 | Linesman, Drowned Mercy, Bellwright | 3 | 2,000, 2,200, 2,500 | `Boss_fights_v1_OPTION.md` |
| Act 3 | Five priest hunts | 3 | not set | `Boss_data_spec_v1_OPTION.md` |
| Act 3 | Last Listener (Draw) | 0 (no fight) | none | `Boss_data_spec_v1_OPTION.md` |
| Act 4 | Wade at the Seal Break | 2 | 2,000 | `Boss_fights_v1_OPTION.md` |
| Act 4 | Six King's Trials | 3 | not set | `Boss_data_spec_v1_OPTION.md` |
| Act 5 | King's Shadow (Dawnlight) | 3 | 3,000 | `Boss_fights_v1_OPTION.md` |
| Act 5 | Cassius | 3, final ward is Celestial | 4,500 plus 150 per living priest (up to 5,250) | `Boss_fights_v1_OPTION.md` |
| Act 5 | The Celestial, tiers 2 and 3 | 3 | GUESS 9,000 and 6,000 | `Claude/scripts/bosses/celestial.json` |

What the curve does and does not do:

- **Health rises gently from 2,000 to 3,000 through the Keepers, then jumps 50 percent for Cassius.** That is a fair step for the one fight the whole game points at. The Celestial's guessed numbers are a further doubling, which is about right for a finale, but they are still guesses.
- **Tier is flat at 3 from the first Keeper to the last, with one dip.** The dip is Wade. A silent, emotional fight at the Act 4 climax may be right for story reasons, but it is the one fight in the stretch with a fixed ward, after five priests whose wards adapt.
- **The middle of the curve is unset.** Priest health and Trial health are blank. Because danger is fixed per place (Difficulty and accessibility v1), priest health should come from where each priest is found, and never from the order they are killed in. Trials are Keepers revisited by a player who now holds Ascension options, so unscaled they will probably be easy.
- **The Act 3 shape is a single peak repeated five times, then nothing.** Five tier 3 fights of the same weight, in any order, with no ramp. Fixed-per-place health gives a ramp by geography only.

## Proposed fixes

Sizes are S, M and L against each other. None of these needs Oriid unless noted; they are pacing shape, and they keep every ruling (seven labyrinths, the Best ending needing all seven Trials, no setting-dependent rewards, danger fixed per place).

| Id | Finding | Proposed fix | Size | Owner | Status |
| --- | --- | --- | --- | --- | --- |
| P1 | Act 3 opens with about {round(BEST[0])} minutes and no set piece | Use the existing nudge table: after 30 minutes with no combat-tier beat, the next nudge is an ambush on a road, a street event, or a priest lead. Add one small Cult scout encounter on the road to each companion recruit (Kaelin and Lirael are pure talk now) | S | Game thread, systems thread |
| P2 | The last priest hunt to the Seal Break is about {DRYS[-1][2]} minutes of talk and hubs, and Act 3 ends on a choice | Stage the Vow: the bell plaza is under a short Cult push (about 4 minutes, three waves, no ward foes) that the player holds before the lever. Act 3 then ends at intensity 4 and the Vow keeps its shape. Wade is the Cult's Right Hand until the Seal Break, so the push is his side's and nothing changes for him | S to M | Story (me), game thread |
| P3 | The Seal Break is the lightest fight in its stretch | Keep Wade tier 2 and 2,000 health, which suit the story. Add pressure with the formation calls he already has: waves of his men on the Good and Bad branches, and a timed collapse of the low walls. The fight gets harder to survive and stays the same length | S | Systems thread |
| P4 | {POST_MIN} minutes after the climax, twelve visits to six labyrinths in a row | Unlock the second pass in two waves of three, with a story spacer between them (a companion window, a district reaction, a Rhen scene). Make each labyrinth one visit, the trial then the second door, with the city between visits. Give every revisit one changed room (the lamps are out, the water has moved), so it reads as a return rather than a replay. The Best ending still needs all of them; none is needed to reach Act 5 | M | Game thread, level designers |
| P5 | The Dawnlight trial and second door sit between the tomb and Cassius, which cuts the run into the climax | Leave the Dawnlight pair available but out of the critical path: the accounts cutscene reads the Trials percent either way | S | Game thread |
| P6 | Act 5 is about {pct(5)} percent of Acts 3 to 5 against the table's {stated(5)} percent | Change the shape table in `Claude/story/Act_scene_breakdown_v1_OPTION.md` to match what the content holds, or cut Act 5 content. I recommend the table change, since the Act 5 content is the payoff. Not edited yet, because the percentages are the game thread's to size | S | Game thread decides, story edits |
| P7 | Priest health is unset, and the Act 3 curve has no ramp | Set each priest's health from its place's danger band, from about 2,400 to 3,000 (GUESS), and give each a different first-ward answer so the five feel different from each other | S | Systems thread |
| P8 | Trial health is unset and the player is far stronger than when they first met the Keeper | Try Keeper health times 1.5 (GUESS) with the same phases, and check it in the first playtest | S | Systems thread |
| P9 | The economy table stops at Act 4 | Add an Act 5 income row, or state that Act 5 has no earning. There are also {POST_MIN} minutes of revisits in Act 4 with no coin line | S | Systems thread |
| P10 | Three spine quests have no talk files of their own: `q_main_sc_3_02` (the vaults), `q_main_sc_3_11` (Lattice) and `q_main_sc_4_03` (leader hunts). They point at other content | Confirm each has its scenes in the game's data. If not, they are empty beats in the spine | S | Game thread |
| P11 | `q_lab_thrum` is tagged Act 3 in the quest data, but the main route plays it in Act 2 and the scene breakdown lists it under Act 2 "if reached" | Pick one. I suggest Act 2 to 3, since the order of the open map allows both | S | Story (me) |
| P12 | After P1, P2 and P4 a new dry stretch shows: Lirael, Saiya's clock, Frostshatter and the Draw labyrinth (a Keeper that is not a fight) run about 90 minutes with no set piece | One short Cult patrol on the Frostshatter climb, travel pressure with no talk file and skippable by stealth | S | Game thread, systems thread |

**Which routes are driest.** The kill-all route has the empty Act 4 hunts. A route that spares or loses priests has timed hunts in Act 4 (about 18 minutes each) and no Overtime, so its Act 4 build to the Seal Break is better than the one charted here.

{AFTER_SEC}## What I would do first

P1 and P2 together (small, they fix both ends of Act 3), then P4 (the biggest single stretch in the three acts), then the asks to the systems thread: P3, P7, P8, P9. P6 and P10 are one check each for the game thread.

## Asks

- **Systems thread:** health numbers for the five priests and the six Trials, the Act 5 income row, and whether the Seal Break can take waves (P3).
- **Game thread:** whether the nudge table can read "minutes since last combat beat" (P1), whether the bell plaza can host a held push (P2), and real playtime numbers to replace the guesses here.
- **Luna:** nothing for wording. P2 and P4 add scenes, so the spacer lines in P4 would need her ear.
"""
STATUS={"P1":"Applied 12/03: talk files a3_scout_groves and a3_scout_veil, encounter specs enc_road_*. Nudge needs the systems thread",
"P2":"Applied 12/03: a3_bell_push_pre and a3_bell_push_post, enc_bell_push",
"P3":"Passed to the systems thread 12/03",
"P4":"Applied 12/03: spacers a4_between_doors_a and _b, two waves, one changed room per labyrinth (kt_*_changed), wave gating in the quest data",
"P5":"Applied 12/03: comment and no gate in the quest data; route order unchanged",
"P6":"Applied 12/03: the shape table in the scene breakdown now carries the whole-game bottom-up shares (Acts 1 and 2 check)",
"P7":"Passed to the systems thread 12/03","P8":"Passed to the systems thread 12/03","P9":"Passed to the systems thread 12/03",
"P10":"Applied 12/03: the vault quest has three steps; the other two pointers carry a note",
"P11":"Applied 12/03: q_lab_thrum is tagged Acts 2 and 3",
"P12":"Applied 12/03: enc_frostshatter_climb in the encounter data"}
out=[]
for l in doc.split("\n"):
    m=__import__("re").match(r"\| (P\d+) \|",l)
    if m and l.endswith("|") and l.count("|")>=6 and m.group(1) in STATUS: l=l+" "+STATUS[m.group(1)]+" |"
    out.append(l)
doc="\n".join(out)
open(ROOT+"/plan/Pacing_audit_acts_3_to_5_v1_OPTION.md","w").write(doc)
print("doc written",len(doc))

json.dump(dict(before=acts,after=acts_after),open(SC+"pacing_audit_numbers.json","w"),indent=1)
