# Writes scripts/encounters/pacing_encounters_v1.json: the encounter, room-change and gating data behind the Acts 3 to 5 pacing fixes (P1, P2, P4, P5).
# Additive data for the game thread; no existing file is changed by it. Run: python3 encounters_pacing.py
import json, os
HERE=os.path.dirname(os.path.abspath(__file__)); OUTS=[HERE+"/encounters","/mnt/project-files/v9-plan/scripts/encounters"]
D={
 "id":"pacing_encounters_v1","draft":True,
 "about":"From Claude/plan/Pacing_audit_acts_3_to_5_v1_OPTION.md. EnemyDef ids follow Boss_data_spec_v1_OPTION.md (cultist, thrall_warden, thrall_hulk). Every number is a GUESS for the systems thread to tune. All foes here are tier 1 (no ward) and never block a main quest on retry.",
 "encounters":[
  {"id":"enc_road_groves","fix":"P1","scene":"sc_3_03","place":"Whispering Groves road, before Kaelin","plays_talk_first":"a3_scout_groves",
   "waves":[{"foes":[{"def":"cultist","count":3}]}],"seconds":"90 to 150","ward_tier":0,"on_win":["road.groves.scouts_down"],"notes":"Small. Its job is to break up an all-talk stretch, not to test the player."},
  {"id":"enc_road_veil","fix":"P1","scene":"sc_3_04","place":"Verdant Veil road, before Lirael","plays_talk_first":"a3_scout_veil",
   "waves":[{"foes":[{"def":"cultist","count":3}]}],"seconds":"90 to 150","ward_tier":0,"on_win":["road.veil.scouts_down"],"notes":"Same shape as the Groves one, with trees for cover."},
  {"id":"enc_frostshatter_climb","fix":"P12","scene":"sc_3_06","place":"Frostshatter Peaks, the climb to the Warrenkin","plays_talk_first":None,
   "waves":[{"foes":[{"def":"cultist","count":2},{"def":"thrall_warden","count":1}]}],"seconds":"about 120","ward_tier":0,"on_win":["road.peaks.patrol_down"],
   "notes":"No talk file: it is travel pressure on the farthest trip in the game, a Cult patrol watching the only climb. Skippable by stealth if the stealth numbers allow it."},
  {"id":"enc_mender_lab","fix":"A1","scene":"sc_2_10","place":"The Mender's lab under the Warrenrow digs","plays_talk_first":None,
   "waves":[{"foes":[{"def":"skirler","count":3,"note":"EnemyDef id to confirm; the Mender's hunt names a skirler flock"},{"def":"thrall_warden","count":1}]}],"seconds":"about 150","ward_tier":0,"on_win":["cult.mender_lab_cleared"],
   "notes":"Acts 1 and 2 pace-check: scenes 2_07 to 2_12 are talk and puzzle for about 55 minutes. This gives the lab one fight, so the run before the crane line is broken. On the Open route the Rabbit Folk lead the way down; on Closed the player is alone. Same fight either way."},
  {"id":"enc_bell_push","fix":"P2","scene":"sc_3_13","place":"Citadel bell plaza stair","plays_talk_first":"a3_bell_push_pre","plays_talk_after":"a3_bell_push_post","then":"a3_vow",
   "waves":[{"foes":[{"def":"thrall_warden","count":3},{"def":"cultist","count":2}]},{"foes":[{"def":"thrall_warden","count":2},{"def":"cultist","count":3},{"def":"thrall_hulk","count":1}]},{"foes":[{"def":"cultist","count":4},{"def":"thrall_hulk","count":1}]}],
   "seconds":"about 240 in all","ward_tier":0,"on_win":["bell.push_held"],
   "notes":"Act 3's closing set piece. The Bell-keeper stays behind the rope and is never a target. Three waves of rising weight, a short breath between them. The Vow plays straight after, so the act ends hot and the choice lands on a quiet plaza. A held push needs no new arena kit: it reuses the plaza block-out."}],
 "nudge":{"fix":"P1","ask":"Can the nudge table read minutes since the last combat-tier beat? Proposal: after 30 minutes with none, the next nudge is an ambush on a road, a street event, or a priest lead, in that order of availability. Systems thread owns the table (Interest 60/40/25/15/5)."},
 "changed_rooms":{"fix":"P4","about":"One change per labyrinth on the second pass, so a revisit reads as a return. The narration card is kt_<el>_changed. These are level-side notes for the game thread.",
  "rooms":[
   {"labyrinth":"pyre","change":"Every brazier starts unlit. The first room's lamp rule runs in reverse: light them all to open the door."},
   {"labyrinth":"hoarfrost","change":"The bridge hall is a hand narrower and the chasm a hand wider; the two-in-step crossing is tighter."},
   {"labyrinth":"volt","change":"The line is live with the power cut. Switch order matters from the first node; two nodes arc on a timer."},
   {"labyrinth":"aqua","change":"The basins are moved: the lowest room is shallow water over the old floor, and the cleansing basins sit in different places."},
   {"labyrinth":"thrum","change":"Roots have grown over the bells; each bell now sounds through the wood, a beat late."},
   {"labyrinth":"draw","change":"The dark is heavier: the player's light radius is halved in the last three rooms."}]},
 "trial_waves":{"fix":"P4","about":"The six second-pass pairs are played as three plus three, with a breath after each wave.",
  "wave1":["pyre","hoarfrost","volt"],"spacer_a":{"quest":"q_main_sc_4_09a","talk":"a4_between_doors_a","opens":"trials.wave2","needs":"any two of the wave 1 Trials"},
  "wave2":["aqua","thrum","draw"],"spacer_b":{"quest":"q_main_sc_4_09b","talk":"a4_between_doors_b","needs":"any two of the wave 2 Trials","note":"names the tomb; sets nothing"},
  "visit_shape":"One visit per labyrinth: the King's Trial, then the second door, with the city between visits. About 22 minutes a visit.",
  "dawnlight":"The Dawnlight Trial and second door stay optional for the story and required for the Best ending. They are never a gate on Cassius or on the accounts cutscene (fix P5); q_main_sc_5_02 has no Trial condition."},
 "systems_asks":{"P3":"Wade (Seal Break): keep tier 2 and 2,000 health. Add formation-call waves of his men on the Good and Bad branches and a timed collapse of the low walls.",
  "P7":"Priest health from each priest's place (danger band), about 2,400 to 3,000 as a first guess, never from kill order. Give each priest a different first-ward answer (already in the spec).",
  "P8":"King's Trial health: try the Keeper's health times 1.5, same phases, checked in the first playtest.",
  "P9":"Economy: add an Act 5 income row (or state Act 5 has no earning) and a line for the second-pass revisits.",
  "A_S1":"Keeper health for the Cinder Warden (Pyre) and the Rime Bride (Hoarfrost) is not in the spec. The ladder should start below the Linesman's 2,000; first guess 1,200 and 1,600.",
  "A_S2":"Act 2 is about 60 percent optional side content by this model. Run the economy and level pacing on both a spine-only path and a full-completion path.",
  "A_S3":"EnemyDef ids for the Mender's lab hybrids (skirler and the rest)."}
}
for d in OUTS:
    os.makedirs(d,exist_ok=True)
    body=json.dumps(D,indent=2,ensure_ascii=False); open(d+"/pacing_encounters_v1.json","w").write("{\n  // [DRAFT - Claude] Pacing fix data for the game and systems threads (Acts 3 to 5 audit, 2026-12-03). Luna owns wording of the talk files it names.\n"+body[2:]+"\n")
print("ok")
