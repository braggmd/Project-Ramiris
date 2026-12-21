# The Celestial fight script, tiers 1 to 3, FINAL DRAFT (coordinator relay 22:33Z, 12/02/2026).
# Canon: [Oriid Direct - 16:15 / 16:23 - 12/02/2026] one higher-dimensional being, hive-mind-like, corrupted by the seven sins, toys with
# mortals; tier 1 plays on the moon, tier 2 the stopped-time sky battle for an Awakened player, tier 3 the crash into the land; stalemate,
# then Ramiris steps in (a5_ramiris_<shape>, her single line). Data: data/bosses/celestial.json (systems).
# Total Power payoff: at the stalemate, on ending.best_ready (Field Grammar 100%), the player writes the last word the First King ran out of
# (cel_last_word), and Ramiris uses it. Placeholders for Luna.
from lib import *
import lib
def seq(id,comment,lines,scene,when,speaker):
    nodes=[N(f"l{i+1}",w,l,next=(f"l{i+2}" if i+1<len(lines) else None)) for i,(w,l) in enumerate(lines)]
    conv(id,comment,"l1",nodes,scene,when,speaker)
C="The Celestial (chorus)"

# Voice direction [Oriid Direct - 17:38 - 12/02/2026, via coordinator]: it speaks as a choir of the voices it swallowed. Tier 1 is silent:
# a puppet body, a consciousness acting and reacting without inhabiting it. In tier 2 it comes back into the body (its hand out of the water,
# then back in) and only then speaks. It says very little. Slow, drawn out, monotone. Mildly entertained, like watching a microbe; it never
# sees the player as a threat, and it is never happy. The unknown itself: fear. Ellipses mark held pauses (about a second each).

# ----- Tier 1 ends: the puppet goes slack -----
seq("cel_notice","Tier 1 ends on the stair: socket 7 lit, the player on the top step. The puppet body goes slack; the consciousness withdraws, then returns into it. No speech yet.",[
 ("Narration","The games stop. The thing in the room goes slack, like a coat with nobody in it."),
 ("Narration","For a moment there's nothing here at all. Then something very large puts itself back inside it, the way you'd put a hand back into water."),
 ("Narration","This time it's in there. And it's looking at you.")],"Moon prison, tier 1 to 2","stair_of_seven: socket 7 lit with the player on the top step (celestial.json endsWhen)","Narration")

# ----- Tier 2: outside time; it speaks -----
seq("cel_tear","Tier 2 begins. Its first words. It tears the room like a page; time stops for everyone else.",[
 (C,"...There... you are."),
 ("Narration","It tears the room in half like a page. Behind the tear is the sky over the city, and the sky has stopped. Rain hangs in strings of glass. Your companions are frozen mid-word. You aren't.")],
 "celestial_sky, tier 2 start","On entering tier 2 (best route, Awakened player or Saiya)","The Celestial, then narration")
CH=[
 ("cel_t2_sky_tear","Tier 2, stage 0, adds sky_tear.",[(C,"Small... thing.")]),
 ("cel_t2_horizon_fold","Tier 2, stage 1, adds horizon_fold.",[(C,"You rub... against us. As they did.")]),
 ("cel_t2_pull_down","Tier 2, stage 2, adds pull_down: it drags both of them down into the land.",[(C,"...Down.")]),
 ("cel_t2_step_through","Tier 2: the player steps through time on a perfect dodge. First time only.",[(C,"...Hm.")]),
 ("cel_t2_caught","Tier 2: the player takes a heavy hit. Two variants, never twice in a row, at most once a minute.",[(C,"Still... moving."),(C,"...Again.")]),
 ("cel_t2_summit","Tier 2: the Summit's dead in the choir. Once, at 50% health, if moon.summit_watched.",[(C,"Join... hands."),("Narration","A young man's voice says it, somewhere inside the others.")]),
]
for id,c,lines in CH:
    seq(id,c,lines,"celestial_sky, tier 2",c.split(". ",1)[1] if ". " in c else c,"The Celestial")
# Seven sins, one voice alone out of the choir. One word or two; flat.
SINS=[("wrath","Wrath","All... of you."),("envy","Envy","A body. ...How brief."),("greed","Greed","More."),("sloth","Sloth","Lie... down."),
 ("gluttony","Gluttony","Still... empty."),("desire","Lust","Stay."),("pride","Pride","...Kneel.")]
for k,name,l in SINS:
    seq(f"cel_sin_{k}",f"Sin bark, {name}: one voice alone out of the choir. Plays when a {k} move fires in tiers 2 or 3; once per fight.",[
     (f"The Celestial ({name}, alone)",l)],"celestial_sky / celestial_crater",f"When a {k} move fires; once per fight","The Celestial (one voice)")

# ----- Tier 3: the land -----
seq("cel_crash","Tier 3 begins. They crash into the Endless Reach; to everyone else it happens in an instant.",[
 ("Narration","You hit the ground together and the Reach comes apart under you like dry bread. A watchtower leans and stops, mid-fall, in the frozen air."),
 (C,"...Ground.")],"celestial_crater, tier 3 start","On landing (pull_down finished)","Narration, then the Celestial")
seq("cel_t3_paper_ground","Tier 3, stage 0, adds paper_ground.",[(C,"Paper.")],"celestial_crater, tier 3","Stage 0","The Celestial")
seq("cel_t3_sin_storm","Tier 3, stage 1, adds sin_storm: every voice at once, one word.",[(C,"...We.")],"celestial_crater, tier 3","Stage 1","The Celestial")
seq("cel_t3_frozen","Tier 3: the first time a player's blow passes through a frozen person.",[(C,"You... keep them. ...Curious.")],"celestial_crater, tier 3","First pass-through on a frozen person","The Celestial")
seq("cel_stalemate","The stalemate: both bars lock at 15%. It keeps a slight edge. Before a5_ramiris_<shape>.",[
 ("Narration","Neither of you can land the last blow. You're both spent, and it is a little less spent than you."),
 (C,"...Nearly.")],
 "celestial_crater, stalemate","Both health bars locked (stalemateAtPct)","Narration, then the Celestial")

# ----- Total Power payoff -----
conv("cel_last_word","Total Power payoff, after Ramiris's line (a5_ramiris_*), on ending.best_ready (Field Grammar 100%). The player writes the word the First King ran out of; Ramiris speaks it into the seal and the Celestial ends for good (Oriid card 16:38).","a",[
 N("a","Narration","In the frozen air between you and it, a line of Field Grammar hangs unfinished: the First King's seal, nine hundred years short of one word.",options=[
  O("Write the last word.","b",need=["ending.best_ready"],set=["celestial.last_word"])]),
 N("b","Narration","You know it. You've been learning it the whole way here, one page at a time. It's a very small word.",next="c"),
 N("c","Narration","Ramiris takes it from your hand as gently as you'd take a coin from a child. Then she says it to the thing in front of you.",next="d"),
 N("d","Narration","It doesn't scream. It stops everywhere at once, the way a song stops. Then time comes back, and it's raining.")],
 "celestial_crater, after a5_ramiris_*","Best only, immediately after a5_ramiris_<ws.ramiris.shape>","none (narration card)")

lib.write(["celestial","/mnt/project-files/v9-plan/scripts/celestial"],"The Celestial fight: when each line plays","PLAY_WHEN.md")
