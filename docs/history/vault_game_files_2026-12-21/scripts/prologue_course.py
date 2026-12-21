# Prologue course wiring v1 (2026-12-03, coordinator relay 01:22Z): the Prologue quests mapped onto the Festival escape course beats,
# the event names the course raises, which talk file each event plays, and staging for the Cascade and the spare inside the course.
# Writes scripts/cutscene_direction/prologue_course_v1.json (sync skips cutscene_direction/) and story/Prologue_course_wiring_v1_OPTION.md. DRAFT.
import json, os, re, shutil
ROOT=os.path.dirname(os.path.dirname(os.path.abspath(__file__))); S=os.path.join(ROOT,"scripts"); MIR="/mnt/project-files/v9-plan"
BAD=[re.compile(r",\s*not\s+\w+",re.I),re.compile(r"\bnot\s+\w+,\s*but\b",re.I),re.compile(r"\b(combo|favor|color|lamp-bearer)\b",re.I)]
def L(s):
    for b in BAD: assert not b.search(s),s
    return s
TALK=os.path.join(S,"prologue_act1")
def have(t): return os.path.exists(os.path.join(TALK,t+".json")) or os.path.exists(os.path.join(S,"kings_fingers",t+".json"))

# Event names: course.fest.<beat>.<event>. The course raises each event once per run and also sets it as a flag (so quest steps can read it).
# play: talk file to run. start: node to start from when it is not the file's start. mode: card (stops play, the usual Converse),
# bark (plays in the world as a subtitle, no stop), stage (a stage space with camera marks), cutscene (Cutscene.Play).
BEATS=[
 dict(beat="origin_<origin>",quest="q_main_sc_p_01",events=[
   dict(ev="course.fest.origin.enter",when="The run starts in the origin room (spawn fest_start_family / _orphan / _escaped)",play="pro_origin_orphan or pro_origin_escaped",mode="card",note="Orphan and escaped play on entry, after 3 s"),
   dict(ev="course.fest.origin.door",when="Family origin: Use on the flat's door",play="pro_origin_family",mode="card",note="The parent stands at the door; the promise option sets the run goal"),
   dict(ev="course.fest.origin.done",when="The child steps out of the origin room",play=None,mode=None,note="Quest q_main_sc_p_01 is done by the talk (scene:pro_origin_*)")]),
 dict(beat="ring_entry",quest="q_main_sc_p_02",events=[
   dict(ev="course.fest.ring_entry.enter",when="x<=40 on the west spoke street",play="pro_ring_friend",mode="card",note="Tam runs to the halo stair after the card; the race needs no win")]),
 dict(beat="lamp_tender",quest="q_main_sc_p_02",events=[
   dict(ev="course.fest.lamp_tender.talk",when="Use on the lamp-tender",play="pro_ring_lamp",mode="card",note="'Light it.' sets fest.lit_wick (talk flag wins; the block-out's fest.wick.lit is dropped). The wick then lights in the hand as the first fire")]),
 dict(beat="stall_tag",quest="q_main_sc_p_02",events=[
   dict(ev="course.fest.stall_tag.enter",when="Within 6 m of the stall roofs",play="pro_stall_tag",mode="card",note="")]),
 dict(beat="bell_game",quest="q_main_sc_p_02",events=[
   dict(ev="course.fest.bell_game.talk",when="Use on the stall keeper",play="pro_bell_game",mode="card",note="'Throw.' closes the card and puts three pebbles in hand. Its flag fest.bell_rung is set on the hit below, so move the set from the option to the hit"),
   dict(ev="course.fest.bell_game.hit",when="A pebble hits the bell",play="pro_bell_game",start="ring",mode="bark",note="Guard at x=18 turns to the bell. Set fest.bell_rung here"),
   dict(ev="course.fest.bell_game.miss3",when="Third pebble missed",play="pro_bell_miss",mode="bark",note="New bark. No flag")]),
 dict(beat="ring_extras",quest="q_main_sc_p_02",events=[
   dict(ev="course.fest.dais.near",when="Within 8 m of the Dais steps before the speech",play="pro_ring_guard; kf_rook_dais, kf_arden_dais, kf_fane_dais by their own needs",mode="bark",note="Optional"),
   dict(ev="course.fest.moon.look",when="Camera pitched up over 35 deg for 2 s near the stalls",play="pro_ring_stall",mode="bark",note="Optional")]),
 dict(beat="crawl_gap",quest="q_main_sc_p_02 done, q_main_sc_p_03",events=[
   dict(ev="course.fest.crawl_gap.enter",when="Entering the 3 x 0.8 x 2 m gap under the Dais front edge",play="pro_speech",mode="stage",note="Stage 'speech' with the direction finals' camera marks (camera never leaves the gap). Ends q_main_sc_p_02 (done reads this flag) and sets fest.heard_speech")]),
 dict(beat="cascade",quest="q_main_sc_p_04",events=[
   dict(ev="course.fest.cascade.start",when="pro_speech ends (its last node i_s2)",play="cs_p_cascade",mode="cutscene",note="Stage 'cascade', 7 shots, see staging below"),
   dict(ev="course.fest.cascade.control",when="cs_p_cascade ends; the child is placed at the crawl-gap mouth facing south",play="pro_cascade",mode="bark",note="Crowd barks, positional. Quest q_main_sc_p_04 is done on this talk"),
   dict(ev="course.fest.cascade.crowd",when="2 s after control",play="pro_run_crowd",mode="bark",note="New"),
   dict(ev="course.fest.cascade.east",when="4 s after control, from the Guard at the west spoke mouth (x=25, z=0)",play="pro_run_east",mode="bark",note="New. The pull west. The first Thrall turns toward the running crowd at x=20 at the same moment")]),
 dict(beat="hooded_alley",quest="q_main_sc_p_05",events=[
   dict(ev="course.fest.hooded_alley.pull",when="x>=32 in the stall alley",play="pro_hooded",mode="stage",note="The hand pulls the child under the cart; the Thrall passes at 0.5 m on its path. 'pull' plays as a whisper bark during the pass; 'count' with its two choices plays as a card only after the Thrall is 6 m past. Face never shown. Quest done on this talk"),
   dict(ev="course.fest.dais_stone.near",when="Within 4 m of the Dais stone after the Cascade",play="kf_fane_knife",mode="bark",note="Optional, off the route")]),
 dict(beat="lamp_row",quest="(escape, q_main_sc_p_05 is already done)",events=[
   dict(ev="course.fest.lamp_row.enter",when="x>=40 on the west spoke street",play="pro_lamp_row",mode="bark",note="South lamps start going out one by one"),
   dict(ev="course.fest.lamp_row.lit",when="On the lit side for 3 s with a Thrall within 15 m, once",play="pro_lamp_row_lit",mode="bark",note="New")]),
 dict(beat="bell_alley",quest="(escape)",events=[
   dict(ev="course.fest.bell_alley.enter",when="Within 6 m of the alley mouth (x=95, z=-5)",play="pro_bell_alley",mode="bark",note="Revised text: the Thrall in the mouth, then the bell in the lamp-row niche at x=103, z=-3"),
   dict(ev="course.fest.bell_alley.lured",when="The niche bell rings and the Thrall leaves the mouth",play=None,mode=None,note="Flag only (no story use yet)")]),
 dict(beat="grab_corner",quest="(escape)",events=[
   dict(ev="course.fest.grab_corner.grab",when="The scripted lunge at x=95, z=-30",play=None,mode=None,note="Built grab, second check always allowed. The Warden captures and never strikes (Pack Law, no child): collar seized, child lifted, no damage. No line during the grab: the child's breath and the Warden's growl only"),
   dict(ev="course.fest.grab_corner.free",when="The child breaks free",play="pro_grab_free",mode="bark",note="New. A shutter opens above as the line plays")]),
 dict(beat="the_spare",quest="q_main_sc_p_06",events=[
   dict(ev="course.fest.spare.enter",when="Within 12 m of the collapsed stall (x=120, z=-30)",play="pro_spare",start="pinned",mode="stage",note="Stage 'spare', see staging. The runner's line plays as a bark; the three options are hand actions, never a card"),
   dict(ev="course.fest.spare.wait",when="Within 6 m for 12 s with no action, once",play="pro_spare_wait",mode="bark",note="New. Nothing else happens; no timer"),
   dict(ev="course.fest.spare.lift",when="Use held 2 s on the frame (bark pro_spare_lift at 1 s)",play="pro_spare",start="helped",mode="bark",note="Sets fest.mercy.public, heart good, road lantern, major 1 (the option's own sets)"),
   dict(ev="course.fest.spare.take",when="Use on the satchel strap",play="pro_spare",start="took",mode="bark",note="Sets fest.took_satchel, road iron, major 1. Gives the bread-stamp item"),
   dict(ev="course.fest.spare.walk",when="Leaving the 12 m radius west (toward the route) with no action",play="pro_spare",start="left",mode="bark",note="Sets fest.mercy.left, major 1. Plays only if the child turns to look back within 5 s; the flag is set either way")]),
 dict(beat="spine_street",quest="(escape)",events=[
   dict(ev="course.fest.spine_street.enter",when="x>=130",play="pro_spine_call",mode="bark",note="")]),
 dict(beat="citadel_stair",quest="q_main_sc_p_07",events=[
   dict(ev="course.fest.citadel_stair.bitten",when="The Pack Hunter's bite lands (scripted, any health)",play="pro_stair",mode="cutscene",note="cs_p_citadel_stair, then the talk")]),
 dict(beat="lockdown_gate",quest="(hand-off to Act 1)",events=[
   dict(ev="course.fest.lockdown_gate.enter",when="Spawn after_stair in the Lockdown gate room",play="pro_lockdown_gate",mode="card",note="New. Then the festival's Completed event and the shelter rooms (spawn shelter_cots)")]),
]
for b in BEATS:
    for e in b["events"]:
        for t in (e["play"] or "").replace(";",",").replace(" or ",",").split(","):
            t=t.strip().split(" ")[0]
            if t.startswith(("pro_","kf_")): assert have(t),(e["ev"],t)
        L(e["note"])

# ---------- staging inside the course ----------
STAGES={
 "cascade":dict(file="cs_p_cascade",direction="Claude/scripts/cutscene_direction/direction.json cutscenes.cs_p_cascade (7 shots, camera, light, block, sfx, music)",
  frame="cs_p_cascade's local frame has the Dais top at local z=4.6. Place it in the course by adding (0, 0, +7.4), so the Dais front edge sits at the course's (0, 12). Rotation 0.",
  fixes=["Move the Thralls actor from local [-9,0,12] to local [12,0,-2] (course x=12, z=5.4, on the west spoke grates). The direction says the grates lift along the west spoke, and the course's first Thrall turns at x=20.",
         "Shot 2's camera then moves with them: from [12,0.6,-6], look at [12,0,-2].",
         "The child is in the crawl gap during the whole cutscene; no shot shows the gap. That keeps the hand-off clean."],
  handoff=["On the last shot's end, cut (no fade) to the gameplay camera behind the child at the crawl-gap mouth (0, 10.5), facing south (yaw 180), crouched.",
           "festival_attack keeps running from the cutscene into play, with no restart.",
           "Crowd AI switches to flee the same frame: the crowd runs south and west, toward the Citadel hill. Never more than 4 Cult foes in view.",
           "Barks: pro_cascade at 0 s (two crowd voices behind the child, toward the Dais), pro_run_crowd at 2 s, pro_run_east at 4 s from the Guard at (25, 0) who points west, up the hill, with his whole arm.",
           "The child stays crouched until the stick moves. No hint for 5 s. Then the move picture shows once."],
  actors="cassius (Dais), guard_a/b/c (Dais foot), crowd (south of the pillar), thralls (west spoke grates), herald (Dais, shot 1 only, small)."),
 "spare":dict(file="pro_spare",direction="No cutscene. The spare plays in control, with the camera helped and nothing taken away from the player.",
  frame="Course (x=120, z=-30), the collapsed stall on the cross street.",
  set_dressing=["A market stall frame fallen at a slant, its lantern on the ground still lit, the only amber in the street.",
                "The runner pinned at the hips, grey robe, hood down, young, no ward, holding one arm. The satchel strap across the chest, in easy reach.",
                "Three windows above the stall on the north side. On approach (12 m) two of them light up and a face shows in each. That makes 'where everyone can see' true before the choice."],
  camera=["At 12 m, ease the gameplay camera over 0.6 s to frame the runner screen-right at child height, fov 50. The player keeps full control and can look away.",
          "No letterbox, no wheel, no card. The use pictures show on the frame (hold) and on the strap (press), each once.",
          "Leaving 12 m eases the camera back over 0.6 s."],
  outcomes=[dict(choice="lift",how="Hold Use 2 s on the frame. The frame rises 0.4 m; pro_spare_lift at 1 s; at 2 s the runner slides out.",
                 show="A 2.5 s camera mark at child height: the runner stands, holds the arm, stares at the child (pro_spare 'helped'), then runs north. The two faces in the windows stay.",sets="fest.mercy.public"),
            dict(choice="take",how="Use on the strap. The satchel slides off into the child's hands.",
                 show="A 2 s close insert on the open satchel: rags, and a bread-stamp with a sheaf cut into it (pro_spare 'took'). During the insert the runner despawns and the frame drops flat. Back in play, the stall is empty.",sets="fest.took_satchel; item fest_bread_stamp"),
            dict(choice="walk",how="Leave 12 m west (toward the route) with no action.",
                 show="A creak behind. The runner despawns once off screen. If the child turns back within 5 s, pro_spare 'left' plays over the empty stall.",sets="fest.mercy.left")],
  light="The ground lantern lights the runner's face from below, amber. The window faces are lit amber from inside. The rest of the street is blue-violet. Nothing else is lit.",
  sound="festival_attack ducks 6 dB inside 12 m. The runner's breath is the loudest close sound. No stinger on any choice: the game never says which was right.",
  rule="The three ways through are equal in effort and time, under 5 s each. No option is highlighted. The major choice list records it (major 1)."),
}
NEW_TALK=["pro_bell_miss","pro_run_crowd","pro_run_east","pro_lamp_row_lit","pro_grab_free","pro_spare_wait","pro_spare_lift","pro_lockdown_gate"]
for t in NEW_TALK: assert have(t),t
FIXES=[
 "q_main_sc_p_06 set fest.mercy.public on every path (walk past and take included). Fixed in quests.py: the talk's own option sets the flag.",
 "q_main_sc_p_02 needed all nine calm scenes, so a player who skipped one could never finish it. It is now done when the child enters the crawl gap (course.fest.crawl_gap) or the speech plays.",
 "q_main_sc_p_05 needed kf_fane_knife, which sits off the route at the Dais stone. It is now done on pro_hooded; the knife stays optional.",
 "pro_bell_alley said the bell hangs at the far end of the alley. Per the 12/02 ruling it is in a niche on the lamp row. Text revised.",
 "Flag names: the course uses the talk's flags (fest.lit_wick, fest.mercy.public / fest.mercy.left / fest.took_satchel). The block-out's fest.wick.lit, fest.spare.<choice> and heart.major.01 should be dropped; the option's heart and major_choice fields already carry the Heart major.",
 "fest.bell_rung was set by choosing 'Throw.', before any throw. On the course it is set on the hit event.",
]
data=dict(schemaVersion=1,draft=True,status="DRAFT, story thread (Claude) 2026-12-03",
 about="Prologue quests mapped to the Festival escape course. Event names are course.fest.<beat>.<event>; the course raises each once and sets it as a flag. Mode card = Converse (stops play), bark = in-world subtitle, stage = stage space with camera marks, cutscene = Cutscene.Play.",
 order=[b["beat"] for b in BEATS],beats=BEATS,stages=STAGES,new_talk=NEW_TALK,fixes=FIXES,
 retire="Once the course runs the quest, the Ring-plaza talk-card triggers for pro_ring_*, pro_stall_tag, pro_bell_game, pro_speech, pro_cascade, pro_hooded, pro_lamp_row, pro_bell_alley, pro_spine_call and pro_spare are removed. The talk files stay; only their triggers move to the events above.")
od=os.path.join(S,"cutscene_direction"); jp=os.path.join(od,"prologue_course_v1.json")
json.dump(data,open(jp,"w"),indent=1,ensure_ascii=False)

D=["POSITION Prologue course wiring v1 (Claude): OPTION, paper only. Not canon. The game and levels threads own the build.\n",
"# Prologue on the escape course: wiring and staging (DRAFT)\n",
"Claude · 2026-12-03. Data: `Claude/scripts/cutscene_direction/prologue_course_v1.json` (generator `Claude/scripts/prologue_course.py`). Course: `Claude/scripts/levels/festival_blockout.json` and the levels thread's `--level=festival`.\n",
"## In short\n",
f"- **Every Prologue quest now has a course beat and an event.** {sum(len(b['events']) for b in BEATS)} events named `course.fest.<beat>.<event>`, in route order. Each says which talk file plays and how (card, bark, stage or cutscene).",
f"- **{len(NEW_TALK)} new lines** fill the gaps the course opened: the pull west to the Citadel hill after the Cascade, the lit-side warning, the voice after the grab, the runner's wait and lift, a missed bell, the crowd, and the Lockdown gate hand-off.",
f"- **{len(FIXES)} fixes** in the quests, talk and flags (below). The real bug: the spare quest set the public mercy whatever the player did.",
"- **Staging** for the Cascade (placement, one actor fix and the hand-off into play) and for the spare (no cutscene: three hand actions with the camera helped).\n",
"## Fixes made\n"]+[f"- {f}" for f in FIXES]+["","## Route order and events\n","| Beat | Quest | Event | When | Plays | Mode | Note |","|---|---|---|---|---|---|---|"]
for b in BEATS:
    for e in b["events"]:
        p=(e["play"] or "-")+(f" from `{e['start']}`" if e.get("start") else "")
        D.append(f"| {b['beat']} | {b['quest']} | `{e['ev']}` | {e['when']} | {p} | {e['mode'] or 'flag'} | {e['note']} |")
D+=["","Every event is also set as a flag of the same name, so quest steps can read it (`q_main_sc_p_02` reads `course.fest.crawl_gap`).\n",
"## New lines\n","| File | Who | Line |","|---|---|---|"]
for t in NEW_TALK:
    s=open(os.path.join(TALK,t+".json")).read(); s=re.sub(r'^\s*//.*$','',s,flags=re.M); d=json.loads(s)
    for n in d["nodes"]: D.append(f"| `{t}` | {n['who']} | {n['line']} |")
c=STAGES["cascade"]; sp=STAGES["spare"]
D+=["","## Staging: the Cascade (`cs_p_cascade`)\n",f"Shot list and direction: {c['direction']}.\n",f"- **Placement.** {c['frame']}"]+[f"- **Fix.** {x}" for x in c["fixes"]]+[f"- **Actor marks.** {c['actors']}","","**Hand-off into play:**\n"]+[f"{i+1}. {x}" for i,x in enumerate(c["handoff"])]
D+=["","## Staging: the spare (`pro_spare`)\n",f"{sp['direction']} Place: {sp['frame']}\n","**Set dressing:**\n"]+[f"- {x}" for x in sp["set_dressing"]]+["","**Camera:**\n"]+[f"- {x}" for x in sp["camera"]]+["","| Choice | How | What the player sees | Sets |","|---|---|---|---|"]
for o in sp["outcomes"]: D.append(f"| {o['choice']} | {o['how']} | {o['show']} | `{o['sets']}` |")
D+=["",f"- **Light.** {sp['light']}",f"- **Sound.** {sp['sound']}",f"- **Rule.** {sp['rule']}","","## Retiring the plaza cards\n",data["retire"],"",
"## Canon update (2026-12-03)\n","The Citadel is a very large castle on a raised hill to the west, a bit over the plaza; its front half was never built, and the Ring-to-Citadel climb is a cutscene [Oriid Direct - 06:57 - 12/02/2026]. The course frame keeps its numbers with +x now pointing west toward the hill, so the levels thread mirrors the course onto the map. Event and file ids keep their old names (`course.fest.cascade.east`, `pro_run_east`) so nothing already wired breaks.\n","## Guesses\n","Distances, seconds and the window faces are mine. The Guard at the west spoke mouth and the gate Guard are new unnamed parts."]
dp=os.path.join(ROOT,"story/Prologue_course_wiring_v1_OPTION.md"); doc="\n".join(D)+"\n"; L(doc)
open(dp,"w").write(doc)
for sub,src in (("scripts/cutscene_direction",jp),("story",dp)):
    os.makedirs(os.path.join(MIR,sub),exist_ok=True); shutil.copy(src,os.path.join(MIR,sub,os.path.basename(src)))
print(sum(len(b["events"]) for b in BEATS),"events,",len(NEW_TALK),"new talk")
