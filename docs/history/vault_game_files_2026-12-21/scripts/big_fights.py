# Full fight scripts for the big non-Keeper bosses (2026-12-03, coordinator relay 20:42Z).
# The Celestial final fight on Oriid's direction (relayed): phase 1 is a silent puppet body; phase 2 is the chorus voice, sparse, drawn out
# and faintly amused, like watching a microbe. Cassius (Overtime and the door), Wade's duel (the bad branch at the plaza door), and the five
# priests' Stands (Cassius makes the sixth, per Canon cross check S12; the Vestal is cut).
# Moves and numbers come from v9-data/data/bosses/*.json; existing per-move barks stay in boss_talk/ (bs_*) and existing Celestial talk in
# celestial/ (cel_*). This adds the phase beats as talk cards in scripts/big_fights/ (gf_*), and event lines, move answers (parry, dodge,
# break, weave art) and phase plans in scripts/encounters/big_fight_scripts_v1.json. DRAFT.
import os, sys, re, json
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import N, conv, write, no_three, BAD
HERE=os.path.dirname(os.path.abspath(__file__))
X=BAD+[re.compile(p,re.I) for p in [r"\bfavou?r\b",r"\bcolor\b",r"\bposture\b",r"\bcombo\b",r"\blamp-bearer\b",
   r"\b(temperance|chastity|diligence|kindness|charity|humility|patience|patient)\b"]]
def lint(w,s):
    for b in X: assert not b.search(s),(w,s)
    no_three(w,s)
def cards(id,c,lines,scene,when,need=None,speaker=None):
    for w,l in lines: lint(id,l)
    conv(id,c,"n0",[N(f"n{i}",w,l,next=(f"n{i+1}" if i+1<len(lines) else None)) for i,(w,l) in enumerate(lines)],scene,when,speaker or lines[0][0],need=need)
NA="Narration"; CH="The Celestial (chorus)"; CA="Cassius Thorne"
B={}   # id -> fight script

# =====================================================================================================================
# THE CELESTIAL. Phase 1: the puppet (tier 1, moon prison, silent). Phase 2: the chorus (tiers 2 and 3, existing cel_* placed).
# =====================================================================================================================
SC="sc_5_05 moon prison / celestial_sky / celestial_crater"
cards("gf_cel_puppet","Tier 1 begins: the puppet body comes through the membrane. It never speaks.",[
 (NA,"Something comes down through the membrane on threads of violet light. It has the shape of a person, roughly, the way a coat on a hook has the shape of a person."),
 (NA,"Moon-stone for skin. Cult grey hanging off it in rags. No face, only a smooth place where a face would go."),
 (NA,"It lands without a sound and tilts its head at you, the way a child tilts a jar to see what's inside.")],
 SC,"Tier 1 start, the first time an act begins at any place in the window room (celestial.json tiers[0].startsOn)",speaker=NA)
cards("gf_cel_puppet_silent","Tier 1: the first time the player strikes the puppet. It makes no sound at all.",[
 (NA,"Your blade goes into stone and the stone gives. No cry. No breath. Somewhere far above, a thread goes a little tighter.")],
 SC,"First hit on the puppet",speaker=NA)
cards("gf_cel_puppet_slack","Tier 1: the puppet's guard breaks; it hangs slack on its threads for the reel window.",[
 (NA,"It folds at every joint at once and hangs from its threads, toes trailing on the floor. Now. Whatever you were doing, do it now.")],
 SC,"First break of the puppet (2.2 s reel)",speaker=NA)
cards("gf_cel_puppet_thread","Tier 1: a crushing blow on the slack puppet cuts one thread; its next game is slower.",[
 (NA,"Your heavy blow goes through a thread instead of the stone. It parts like hair. The puppet hangs crooked after that, one arm a little late.")],
 SC,"First crushing blow on a slack puppet",speaker=NA)
GAMES=[("sweep","wrath","The puppet lifts both arms. Bands of light walk across the floor after them. Each one has a single dark gap."),
 ("mirror","envy","It holds up an empty hand. Your last cast blooms in it, the same shape, the same little hitch, and it throws it back."),
 ("gather","greed","It crooks a finger. Everything you've lit starts sliding across the floor toward it."),
 ("lull","sloth","It sits down. Around it, the air goes thick as honey, and you're in it."),
 ("swallow","gluttony","It opens the place where its mouth would be. Every light in a long cone goes into it and doesn't come out."),
 ("lure","desire","A voice you know calls your name from behind the puppet. The voice is in the wrong place."),
 ("fold","pride","It takes hold of the floor by one corner and folds it over like a page. Two halves of the room trade places.")]
for g,sin,line in GAMES:
    cards(f"gf_cel_game_{g}",f"Tier 1: the puppet's first {g} game ({sin}). Silent; narration only.",[(NA,line)],SC,f"First time the {g} game fires in tier 1",speaker=NA)
cards("gf_cel_puppet_caught","Tier 1: the puppet catches the player and undoes the current step.",[
 (NA,"It picks you up by the collar, looks at you for a while, and sets you down six strides back. The socket behind you goes dark. It waits.")],
 SC,"The first time the player is caught in tier 1 (knockback, the step undone)",speaker=NA)
cards("gf_cel_puppet_companion","Tier 1, any companion present: the silence gets to them.",[
 (NA,"Your companion says something to it. A warning, or a joke. The puppet doesn't turn. It's only ever watching you.")],
 SC,"Tier 1, once, with any companion in the room",speaker=NA)
cards("gf_cel_puppet_still","Tier 1 ends on routes where it never gets serious (Good, Iron Seal, Redemption): the seal closes mid-game.",[
 (NA,"The seal takes hold while it's still playing. The puppet stops halfway through a game with one arm raised. Then the threads go slack all at once."),
 (NA,"It drops to the floor and lies there, a heap of stone and rags. Whatever was holding the strings has stopped paying attention.")],
 SC,"Seal closed on the Good, Iron Seal or Redemption routes (no tier 2)",speaker=NA)
# phase 2: the chorus. cel_notice (the puppet goes slack and something puts itself inside) and cel_tear open it.
cards("gf_cel_chorus_first","Phase 2 opens: the first time the chorus speaks, after cel_notice.",[
 (CH,"...Oh."),
 (CH,"...It... moves... on its own."),
 (NA,"A great many voices say it together, slowly, the way you'd say something to yourself while looking down a well.")],
 SC,"After cel_notice, before cel_tear",speaker=CH)
cards("gf_cel_ultra","Tier 2: the player's ultra form lights; the chorus finds it funny.",[
 (NA,"Every power you hold wakes at once and runs through you in a white outline. You lift off the floor of the sky."),
 (CH,"...It... grew... wings. ...How... sweet.")],
 SC,"Tier 2, the ultra embodiment first lights (after cel_tear)",speaker=NA)
cards("gf_cel_frozen_city","Tier 2: flying low over the stopped city.",[
 (NA,"Below you, the Ring is lit and nobody is moving. A woman mid-laugh. A child with one foot off the ground."),
 (CH,"...So... many. ...So... busy.")],
 SC,"Tier 2, the first time the player flies below the rooftop line over the city",speaker=NA)
cards("gf_cel_bolt","Tier 2: grabbing the stopped lightning over the Reach (Volt).",[
 (NA,"You take hold of the lightning where it hangs and throw it. It goes into the thing like a needle into cloth."),
 (CH,"...Ow. ...Ha.")],
 SC,"Tier 2, the first thrown frozen bolt that hits",need=["power.volt"],speaker=NA)
B["celestial"]=dict(name="The Celestial",data="celestial.json",where="The moon prison (tier 1), the stopped sky (tier 2), the crater on the Endless Reach (tier 3)",
 voice="Phase 1 is silent: the puppet never makes a sound, and every card is narration. Phase 2 is the chorus: many voices speaking as one, sparse, with long gaps (written as ...), faintly amused, the way you'd talk to something under a glass. It never shouts. It never explains itself. Sin lines (cel_sin_*) are one voice alone, once each.",
 phases=[
  dict(phase="1: the puppet (tier 1)",trigger="An act begins at any place in the window room",adds="One sin game per stage (sweep, mirror, gather, lull, swallow, lure; fold on the stair only)",
       cards=["gf_cel_puppet","gf_cel_puppet_silent","gf_cel_puppet_slack","gf_cel_puppet_thread","gf_cel_game_*","gf_cel_puppet_caught","gf_cel_puppet_companion","gf_cel_puppet_still"],
       fight="The puppet has a break bar and no ward. Clean hits and parries on its slaps fill the bar; a break hangs it slack for the 2.2 s reel, which is the window to finish the current step (light a socket, set a token, hold an anchor). A crushing blow on the slack puppet cuts one thread and slows its next game by a quarter. It never tries to kill: being caught knocks the player back 6 m and undoes the step."),
  dict(phase="Shift",trigger="Best route: socket 7 lit with the player on the top step",adds="none",cards=["cel_notice","gf_cel_chorus_first","cel_tear"],
       fight="The puppet goes slack; the chorus puts itself inside; the room tears. No input for the cut."),
  dict(phase="2: the chorus in the sky (tier 2)",trigger="cel_tear",adds="sky_tear, then horizon_fold, then pull_down",
       cards=["gf_cel_ultra","gf_cel_frozen_city","gf_cel_bolt","cel_t2_*","cel_sin_*"],
       fight="Flight combat with the ultra form. No ward and no break bar: it takes damage only from ultimates and from stopped-world props thrown into it (a frozen bolt or wave). A perfect dodge stops one attack in the air for a free walk-round. Lines on events below."),
  dict(phase="3: the chorus on the land (tier 3)",trigger="pull_down finishes (cel_crash)",adds="paper_ground, then sin_storm",
       cards=["cel_crash","cel_t3_*","cel_stalemate"],
       fight="Ground combat with the full kit in a frozen world. Here it has a break bar again: each break lets one weave art land as a crushing blow. Frozen people are cover, and hits pass through them. Both health bars lock at the stalemate.")],
 moves=[
  dict(id="sweep",phase="1",tell="Both arms lift; a dark gap line shows on the floor 2 s ahead",answer="Dodge into the gap",weave="Lightning lunge crosses a band in one step"),
  dict(id="mirror",phase="1",tell="An empty hand held up; the player's last cast blooms in it",answer="Parry the copy, or answer with a different power",weave="Any art of a different element breaks the copy"),
  dict(id="gather",phase="1",tell="A crooked finger; lit things slide toward it",answer="Stand on what is lit to hold it",weave="Reeling hook pulls a socket token back"),
  dict(id="lull",phase="1",tell="It sits; a ring of thick air spreads",answer="Dash out",weave="Lightning lunge or Undertow carries the player clear"),
  dict(id="swallow",phase="1",tell="The smooth face opens; a cone darkens",answer="Stand in a lit socket's glow",weave="Dawn cut lights a pool it cannot drink"),
  dict(id="lure",phase="1",tell="A known voice from the wrong place",answer="Follow the real one",weave="none"),
  dict(id="fold",phase="1, stair only",tell="It takes the floor by one corner",answer="Read the new layout",weave="none"),
  dict(id="sky_tear",phase="2",tell="A line of white across the sky, then silence",answer="Perfect dodge to stop it",weave="Ultimates only"),
  dict(id="horizon_fold",phase="2",tell="The horizon lifts at the edges like paper",answer="Fly under the fold, never over it",weave="Ultimates only"),
  dict(id="pull_down",phase="2",tell="Every limb reaches down at once",answer="Unanswerable by design: it drags both into the land",weave="none"),
  dict(id="paper_ground",phase="3",tell="The ground creases in a line",answer="Step off the crease",weave="Shatter slam on the crease breaks it early"),
  dict(id="sin_storm",phase="3",tell="Its voices split apart, one per sin",answer="Each sin repeats its tier 1 game, faster",weave="Answers as in tier 1")],
 lines={"parried":[(CH,"...Oh. ...Again."),(CH,"...It... pushed... back.")],
        "broken":[(CH,"...Hm. ...That... stung."),(CH,"...Look... at... it... go.")],
        "player_down":(CH,"...Up. ...Up... little... thing."),
        "last_quarter":(CH,"...Nearly... as... loud... as... the... first... one."),
        "ultimate_lands":(CH,"...Ha."),
        "phase_2":(CH,"...Hm."),
        "phase_3":(CH,"...Ground.")})

# =====================================================================================================================
# CASSIUS: Overtime (sc_4_07) and the door (sc_5_02)
# =====================================================================================================================
OT="sc_4_07 Overtime"; DR="sc_5_02 The door"
cards("gf_cas_ot_start","Overtime: every priest is dead and Cassius reaches for souls where death counts. The player rides after him.",[
 (NA,"The outskirts, at night. Lights going out in a line along the road, one farm at a time. At the head of the line, a man walking."),
 (CA,"You took all my fingers. So I'll use my hands.")],
 OT,"Overtime start, only if every priest is dead (overtime)",speaker=NA)
cards("gf_cas_ot_stop","Overtime: at each rite-point he stops and kneels; breaking his guard there saves that steading.",[
 (NA,"He kneels in a farmyard with one palm on the earth. The ground under the house starts to go grey."),
 (CA,"Don't. It doesn't hurt them. It's very quick.")],
 OT,"The first rite-point (three in all)",speaker=NA)
cards("gf_cas_ot_saved","Overtime: the player breaks his guard at a rite-point; the steading stays.",[
 (NA,"He reels back off the earth. The grey drains out of the yard. A dog starts barking inside the house as if nothing had happened."),
 (CA,"One. Out of how many?")],
 OT,"Breaking his guard at a rite-point",speaker=NA)
cards("gf_cas_ot_lost","Overtime: the player is too late at a rite-point.",[
 (NA,"The house is still standing. It's very quiet. He gets up, brushes off his knee, and walks on toward the next light.")],
 OT,"A rite-point completes",speaker=NA)
cards("gf_cas_ot_end","Overtime ends: he folds out of sight toward the moon.",[
 (CA,"Enough. Come up and finish it properly. I'll leave the door open."),
 (NA,"He folds out of the world the way he did at the Festival, and the road is dark both ways.")],
 OT,"Overtime ends (all three rite-points resolved)",speaker=CA)
cards("gf_cas_door_open","The door: the fight opens. He draws the First War blade.",[
 (NA,"He folds his coat on the step the way you'd leave it for a friend. Then the blade, long and plain and darker than the room."),
 (CA,"I learned this before your city had a wall. Let's see what they teach now.")],
 DR,"After bs_archon_cassius_pre (or its good or evil version), before the first strike",speaker=NA)
cards("gf_cas_door_parries","The door, phase 0: three clean parries in a row; he gives ground for the first time.",[
 (NA,"Three times his blade comes in and three times you turn it. He steps back. He's smiling."),
 (CA,"There. Somebody taught you properly.")],
 DR,"Phase 0, the first run of three clean parries",speaker=NA)
cards("gf_cas_door_priests","The door, phase 1: one twisted priest craft per living priest; kneeling spared priests are spent.",[
 (NA,"He opens his hand. Light the colour of one of his priests sits in his palm, and the pattern of their craft spills out of it."),
 (CA,"They gave me everything. It would be rude to waste it.")],
 DR,"Phase 1 start, if any priest lives",speaker=NA)
cards("gf_cas_door_spend","The door, phase 1: he spends a kneeling priest (spared in Act 3).",[
 (NA,"In the ring by the door a priest you let go is kneeling. He touches the top of their head, almost kindly. They go to ash."),
 (CA,"You let them go. I never do.")],
 DR,"Phase 1, each kneeling spared priest (spendKneeling)",speaker=NA)
cards("gf_cas_door_alone","The door, phase 1 with every priest dead: no patterns; he says so.",[
 (CA,"Nothing in my hand. You saw to that. Just the blade, then.")],
 DR,"Phase 1 start, if no priest lives",speaker=CA)
cards("gf_cas_door_pull","The door, phase 2: the seal pull drags the player toward the door light.",[
 (NA,"Light pours out of the door in a line across the floor, and the line pulls. You slide toward it, boots squealing."),
 (CA,"Let it take you. Everything rests after.")],
 DR,"Phase 2 start (seal_pull)",speaker=NA)
cards("gf_cas_door_anchor","The door, phase 2: the player anchors against the pull with Hoarfrost or Draw.",[
 (NA,"You freeze your boots to the floor and the pull goes past you like a river round a stone. He looks almost pleased.")],
 DR,"The first anchored seal pull",speaker=NA)
cards("gf_cas_door_mantle","The door, phase 3: the moon's seam opens behind him and the mantle settles on him.",[
 (NA,"Behind him the black seam opens in the prison wall, and something that isn't him rests its weight on his shoulders. His eyes go scarlet all the way through."),
 (CA,"It's waited longer than I have. Let it look at you.")],
 DR,"Phase 3 start (celestial_mantle)",speaker=NA)
cards("gf_cas_door_hand","The door, phase 3: the hand closes, the one unblockable move (white glow).",[
 (NA,"Five lights rise from the floor in a ring round you, white at the edges. Get out. Don't guard. Get out.")],
 DR,"The first hand_of_five",speaker=NA)
cards("gf_cas_door_dazzle","The door, phase 3: Dawn cut dazzles him through the mantle.",[
 (NA,"Your blade comes round bright and he flinches from it. Under the mantle, for a moment, he's only a tired man who hates the light.")],
 DR,"The first Dawn cut landed in phase 3",need=["power.dawnlight"],speaker=NA)
cards("gf_cas_door_last","The door: the last break; he kneels.",[
 (NA,"His guard goes for the last time. He doesn't fall. He kneels the slow way old men kneel and puts the blade across his knees.")],
 DR,"Final break, before the finisher and bs_archon_cassius_defeat",speaker=NA)
B["cassius"]=dict(name="Cassius",data="archon_cassius.json",where="Overtime on the outskirts (sc_4_07, only if every priest is dead) and the door landing inside the false moon (sc_5_02)",
 voice="Calm, courteous, very old. Never raises his voice and never uses a title for himself. He talks to the player like a teacher who has buried every student.",
 phases=[
  dict(phase="Overtime (sc_4_07)",trigger="Every priest dead",adds="Three rite-points along the outskirts road",cards=["gf_cas_ot_start","gf_cas_ot_stop","gf_cas_ot_saved","gf_cas_ot_lost","gf_cas_ot_end"],
       fight="Ride to each rite-point. While he kneels his guard fills slowly by itself; the player must break it before the bar on the steading runs out. He only fights back with first_war_blade and thrust_step here. He cannot be killed in Overtime: at 50 percent health he stands and walks on."),
  dict(phase="Door 0: the blade",trigger="Fight start",adds="first_war_blade, thrust_step",cards=["gf_cas_door_open","gf_cas_door_parries"],
       fight="A sword duel. His guard bar is long and refills fast unless the player parries: three clean parries in a row stagger him for a full 2.2 s reel. Weave arts landing on a reel count as crushing blows."),
  dict(phase="Door 1: the fingers",trigger="First ward break",adds="priest_pattern (one per living priest)",cards=["gf_cas_door_priests","gf_cas_door_spend","gf_cas_door_alone"],
       fight="Each living priest adds one twisted craft: binding crook (parry or cut it in the air), hostage ring (break either sludge figure), sludge tide (Aqua cleans a path), stolen clause (read it back to break it), dimmed arena (Pyre lights the dark stretches). Each spent kneeling priest heals him a little."),
  dict(phase="Door 2: the seal",trigger="Second ward break",adds="seal_pull",cards=["gf_cas_door_pull","gf_cas_door_anchor"],
       fight="The door light drags the player. Hoarfrost (ice boots) or Draw (pull against it) anchors; cover pillars break the line. Reaching the door ends nothing: it throws the player back with damage."),
  dict(phase="Door 3: the mantle",trigger="Third ward break",adds="celestial_mantle, hand_of_five",cards=["gf_cas_door_mantle","gf_cas_door_hand","gf_cas_door_dazzle","gf_cas_door_last"],
       fight="The mantle shortens his reel to 1.2 s. Dawn cut dazzles him and restores the full 2.2 s for that break. The hand closes is the only white-glow move in the fight: dodge, never guard.")],
 moves=[
  dict(id="first_war_blade",phase="0",tell="The blade drinks the light around it",answer="Parry",weave="Ringing blow fills his guard bar fastest"),
  dict(id="thrust_step",phase="0",tell="He sets his back foot",answer="Sidestep, or parry late for a counter",weave="Reeling hook interrupts the step"),
  dict(id="ward_turn",phase="any",tell="His ward ring spins",answer="Reposition; he takes no free hits",weave="none"),
  dict(id="priest_pattern",phase="1",tell="A dead or living priest's colour in his palm",answer="Per craft (see phase 1)",weave="Per craft"),
  dict(id="seal_pull",phase="2",tell="The door light floods the floor in a line",answer="Anchor with Hoarfrost or Draw, or break the line behind a pillar",weave="Undertow carries the player across the line"),
  dict(id="celestial_mantle",phase="3",tell="The black seam opens behind him",answer="Fight inside Dawn cut's light",weave="Dawn cut dazzles"),
  dict(id="hand_of_five",phase="3",tell="Five lights rise from the floor in a ring, white at the edges",answer="Dodge out. Unblockable",weave="Lightning lunge clears the ring")],
 lines={"parried":[(CA,"Good."),(CA,"Again. Like that.")],
        "broken":[(CA,"Ah."),(CA,"I'd forgotten that feeling.")],
        "player_down":(CA,"Take a breath. I'm in no hurry. I never am."),
        "last_quarter":(CA,"You're nearly there. So was he, once."),
        "phase_2":(CA,"Now we see who wants it more."),
        "phase_3":(CA,"I'm sorry. This part isn't me.")})

# =====================================================================================================================
# WADE'S DUEL: the bad branch at the plaza door (sc_4_06). Wade is silent; every beat is a gesture.
# =====================================================================================================================
WD="sc_4_06 Choke 4, the plaza door (Wade's duel)"; WA="Wade"
cards("gf_wade_open","Wade's duel opens after bs_army_wade_pre: he answers the salute, or doesn't.",[
 (NA,"He lowers his visor. The plaza is empty except for the shield rows at the edges, and they don't move."),
 (NA,"He takes the sword in both hands and waits for you to come to him.")],
 WD,"After bs_army_wade_pre (or its good or evil version), ws.wade_branch=bad",need=["ws.wade_branch=bad"],speaker=NA)
cards("gf_wade_guard","Phase 0: the iron guard; his gauntlet takes every blow.",[
 (NA,"Your blow lands on his left gauntlet and stops dead. He doesn't even step back. The iron rings like a bell.")],
 WD,"The first blow stopped by shield_wall",speaker=NA)
cards("gf_wade_ring","Phase 0: Ringing blow cracks the iron guard faster (Thrum).",[
 (NA,"You ring the blow into his gauntlet. The iron answers in a sour note, and his arm comes down a hand's width. He looks at it.")],
 WD,"The first Ringing blow into shield_wall",need=["power.thrum"],speaker=NA)
cards("gf_wade_rows","Phase 1: the formation call; the shield rows close the plaza.",[
 (NA,"He raises a fist without looking away from you. The grey rows step in from the edges and lock shields. The plaza is half the size it was.")],
 WD,"Phase 1 start (first ward break), after bs_army_wade_formation_call",speaker=NA)
cards("gf_wade_well","Phase 2: the ground well; his ward bends the ground round him.",[
 (NA,"He plants his sword. The paving dents in a ring round his feet, and everything loose slides toward him, you included.")],
 WD,"The first ground_well",speaker=NA)
cards("gf_wade_charge","Phase 2: the bull charge, parried into a crushing blow.",[
 (NA,"Head down, shoulder first, he comes across the plaza like a falling wall. You turn it. He goes past you and into the paving on one knee, and gets up again.")],
 WD,"The first parried charge",speaker=NA)
cards("gf_wade_helm","Last quarter: his helm comes off.",[
 (NA,"A blow takes his helm off. It rolls away across the stones. His face is grey and wet and very tired, and he doesn't go after it.")],
 WD,"Last quarter",speaker=NA)
cards("gf_wade_last","The last break: he kneels, sword point down. a4_wade_door's choices follow.",[
 (NA,"His guard goes. He drives the sword point into the paving between you and leans on it, one knee down, head bowed."),
 (NA,"He's waiting for you to decide.")],
 WD,"Final break, then bs_army_wade_defeat and a4_wade_door",speaker=NA)
B["wade"]=dict(name="Wade Merrick",data="army_wade.json",where="The plaza door, Choke 4 (sc_4_06), bad branch only (ws.wade_branch=bad). Good Wade fights beside the player; Ugly Wade walks away",
 voice="Silent, as in his data (silent: true). Every beat is a gesture the narration reads; he never speaks in the duel.",
 phases=[
  dict(phase="0: the guard",trigger="Fight start",adds="cleave, shield_wall",cards=["gf_wade_open","gf_wade_guard","gf_wade_ring"],
       fight="A heavy swordsman. Iron guard stops blows from the front; it breaks to Thrum fastest, or to a clean parry of the cleave that follows it."),
  dict(phase="1: the rows",trigger="First break",adds="formation_call",cards=["gf_wade_rows"],
       fight="The shield rows shrink the arena and push back anyone driven into them. They never attack. Shatter slam into a row opens a gap for the fight to spill into."),
  dict(phase="2: the weight",trigger="Second break",adds="ground_well, charge",cards=["gf_wade_well","gf_wade_charge","gf_wade_helm","gf_wade_last"],
       fight="His Gravitational ward pulls the player in for the cleave. Draw answers the ward; dashing out of the well ring works too. A parried charge drops him for a full 2.2 s reel and the next weave art is a crushing blow.")],
 moves=[
  dict(id="cleave",phase="0",tell="Sword drawn back to the shoulder, two-handed grip",answer="Parry",weave="Flame arc staggers him on the recovery"),
  dict(id="shield_wall",phase="0",tell="Armoured left gauntlet raised across the body, sword low",answer="Go round it, or break it",weave="Ringing blow"),
  dict(id="formation_call",phase="1",tell="Fist raised, no sound",answer="Keep away from the rows",weave="Shatter slam opens a row"),
  dict(id="ground_well",phase="2",tell="The ground dents in a ring round him",answer="Dash out of the ring",weave="Reeling hook pulls him off his footing"),
  dict(id="charge",phase="2",tell="Head down, armoured shoulder forward",answer="Parry for a full reel, or sidestep",weave="Lightning lunge behind him")],
 lines={"parried":[(NA,"He nods once, very slightly."),(NA,"He resets his feet without a sound.")],
        "broken":[(NA,"He takes a step back. Only one."),(NA,"His breath comes hard behind the visor. He lifts the sword again.")],
        "player_down":(NA,"He stands over you and waits. He doesn't strike a fallen opponent. He never has."),
        "last_quarter":(NA,"He looks past you at the door, once, then back."),
        "phase_2":(NA,"He raises a fist. The rows close in."),
        "phase_3":(NA,"He plants his feet, and the ground goes heavy round him.")})

# =====================================================================================================================
# THE FIVE PRIESTS' STANDS (Act 3; the Act 4 Clock versions reuse these at a site near the core, one stage harder)
# =====================================================================================================================
P=[
 ("almoner","Ysolde Varn, the Almoner","The great relief hall in the lower lattice",
  [("arena","The relief hall: she is serving soup to a crowd that doesn't know.",[(NA,"Long steaming tables, and a hundred people eating. She's at the far end with a ladle, smiling at each of them by name."),("Ysolde Varn, the Almoner","Sit. Eat first. We'll talk after.")]),
   ("ledger","Phase 0, social: find the ledger of debts while she talks to the crowd.",[(NA,"While she talks, her clerk's satchel sits open on a bench. The ledger is in it, and your name is on the first page.")]),
   ("hostage","Phase 1: Binders hold hostages in rings of light; break either figure to open a ring.",[(NA,"Two of the black figures step out of the steam and take hold of a family between them. A ring of light closes round all of them."),("Ysolde Varn, the Almoner","They're mine. I fed them. I can do what I like.")]),
   ("storm","Phase 2: the alms storm; coins and bread thrown hard as stones.",[(NA,"She throws open the store and bread and crockery come at you hard as hail.")]),
   ("withdraw","Withdrawal at a quarter health; the chase into the Dustveil cells begins.",[(NA,"She drops the ladle and goes through the kitchen door. Behind you, the crowd hasn't decided whose side it's on.")])],
  "Thrum edge (her Resonant edge power): Ringing blow shatters the hostage rings in one hit."),
 ("shepherd","Radomir Kessel, the Shepherd","The pens on the Reach edge near the Veinworks raid-gate",
  [("arena","The pens: thralls behind hurdles, a Warden on a chain, a Hulk in irons.",[(NA,"Rows of pens under a low sky. The grey things in them don't look up. A big man walks along the hurdles with a crook, counting."),("Radomir Kessel, the Shepherd","Mind your feet. Everything in here is somebody's.")]),
   ("crook","Phase 0: the crook binds; parry it or cut it in the air.",[(NA,"The crook's black chain comes at you low and hooks round your ankle. He pulls gently, like a man bringing in a lamb.")]),
   ("warden","Phase 1: he releases the Warden.",[(NA,"He slips the Warden's collar and steps back to watch it work.")]),
   ("hulk","Phase 3: the chained Hulk; break the chain and it goes for whatever moves nearest.",[(NA,"The chain on the Hulk snaps. It doesn't choose a side. It just goes for whatever's closest, and right now that's him.")]),
   ("withdraw","Withdrawal at a quarter health; the chase through the pens.",[(NA,"He vaults a hurdle and is gone among the pens. Every gate he passes, he opens.")])],
  "Draw edge (his Gravitational edge power): Reeling hook yanks the crook out of his hands for one phase."),
 ("mender","Baltasar Ondrák, the Mender","The lab under the Warrenrow digs",
  [("arena","The lab: tanks, a sickbed row of half-made hybrids, black sludge in the drains.",[(NA,"Tanks along both walls, lit green from inside. A row of beds with shapes under the sheets. He's leaning over one of them, listening to its chest."),("Baltasar Ondrák, the Mender","Gently. Some of them are sleeping.")]),
   ("flock","Phase 0: the Skirler flock.",[(NA,"He taps a tank and it drains. Skirlers pour out of the pipe and up the walls, shrieking.")]),
   ("regrow","Phase 1: the Warden regrows; Aqua cleans the sludge it grows from.",[(NA,"You cut the Warden down and the sludge on the floor crawls back into it. Clean the floor, and there'll be nothing left to crawl.")]),
   ("stitch","Phase 3: the stitch; he sews a downed hybrid back up mid-fight.",[(NA,"He kneels by a fallen hybrid with a needle of black thread and sews it closed while you watch. It sits up.")]),
   ("withdraw","Withdrawal at a quarter health; the chase through flooded tunnels.",[(NA,"He climbs into a tank and pulls the lid down. The tank drains, and so does he.")])],
  "Aqua edge: cleaning a sludge pool takes away the Warden's regrowth for the rest of the fight."),
 ("reader","Konstantin Ruhl, the Reader","The deep stacks under Inkward",
  [("arena","The deep stacks: shelves to the ceiling, his stolen clauses glowing on the pages.",[(NA,"Shelves taller than houses, lit by the pages themselves. He sits at a reading desk in the middle with three books open, mouthing words."),("Konstantin Ruhl, the Reader","Don't interrupt. I'm nearly at the end.")]),
   ("clause","Phase 0: a clause read aloud forbids one action until the player reads it back.",[(NA,"Words rise off his page and hang in the air between you. While they glow, your blade won't leave its sheath. Read them. They're only words.")]),
   ("copy","Phase 1: he copies one power from the player's wheel for the phase.",[(NA,"He reads you like a page, and one of your powers lights up in his hand, spelled a little wrong.")]),
   ("unwrite","Phase 3: unwrite; the floor under the player starts to go blank.",[(NA,"Where he points, the floor loses its pattern, then its weight. Don't stand on the blank bits.")]),
   ("withdraw","Withdrawal at a quarter health; the chase through moving shelves.",[(NA,"He writes a door into the nearest shelf and steps through it. The shelves start to move.")])],
  "Volt edge (his Electrostatic edge power): a charged clause blows apart when read back, staggering him."),
 ("chandler","Mathilde Saur, the Chandler","A substation at or under the Lumen Ring",
  [("arena","The substation: the mains cut out and surge back; she is weakest with the power on.",[(NA,"Copper bus bars hum beside a ledger on a lectern by the main switch. She's reading the dials. She hasn't looked at you yet."),("Mathilde Saur, the Chandler","You're over your allowance. I'll be cutting you off.")]),
   ("dark","Phase 0: lamps out; Pyre lights the dark stretches.",[(NA,"The mains die. In the dark she's quicker than you. Light your own way, or wait for the surge.")]),
   ("dawn","Phase 1: false dawn; a light that looks like morning and dazzles.",[(NA,"A light like morning floods the room from nowhere. It's too even. It has no warmth in it at all.")]),
   ("drink","Phase 3: light drink; she drains every light source, the player's casts included.",[(NA,"She opens her hand and every light in the room bends toward it, yours too. Close the mains before she's full.")]),
   ("withdraw","Withdrawal at a quarter health; the chase across rooftops along the tether lines.",[(NA,"She throws the main switch and the district goes dark. When it comes back, she's on the roof, running along the wires.")])],
  "Pyre edge (her Thermal edge power): a lit Flame arc keeps a dark stretch lit for the whole phase.")]
PRI_LINES={
 "almoner":{"parried":"Ungrateful.","broken":"You'd hit a woman holding a ladle?","player_down":"Lie there. I'll bring you a blanket after.","last_quarter":"Everyone in this hall owes me. Remember that.","phase_2":"Hold them tighter.","phase_3":"Then take it all."},
 "shepherd":{"parried":"Stubborn. Good stock.","broken":"Easy. Easy now.","player_down":"Stay down. That's a good one.","last_quarter":"I'll have to cull something tonight.","phase_2":"Go on. Fetch.","phase_3":"Let the big one off."},
 "mender":{"parried":"Mind my instruments.","broken":"Ah. Ah, that's a nasty one.","player_down":"Don't move. I'll have a look at you in a moment.","last_quarter":"I'm running out of beds.","phase_2":"Up you get.","phase_3":"Hold still, everyone."},
 "reader":{"parried":"Footnote.","broken":"You've torn the page.","player_down":"Stay on the line I wrote you.","last_quarter":"Only a few lines left. For one of us.","phase_2":"Let's see how you're spelled.","phase_3":"Out of the sentence with you."},
 "chandler":{"parried":"That'll cost you.","broken":"Overdrawn.","player_down":"Lights out for you.","last_quarter":"The account's nearly closed.","phase_2":"Look. Morning.","phase_3":"All of it back. Every drop."}}
for key,sp,where,beats,edge in P:
    for suf,c,lines in beats:
        when={"arena":"Entering the Stand arena, after bs_hunt_%s_pre"%key,"withdraw":"At a quarter health (withdrawAt 0.25), before the chase"}.get(suf,f"The {suf} beat in the Stand")
        cards(f"gf_{key}_{suf}",c,lines,f"Priest hunt: the {key} Stand (Act 3)",when,speaker=lines[0][0])
    B[key]=dict(name=sp,data=f"hunt_{key}.json",where=where,voice="As in boss_talk/bs_hunt_%s_* ; these add the event lines."%key,
     phases=[dict(phase=f"Stand, beat {i+1}",trigger=s,cards=[f"gf_{key}_{s}"]) for i,(s,_,_) in enumerate(beats)],
     edge=edge,lines={k:(sp,v) for k,v in PRI_LINES[key].items()})
    for v in PRI_LINES[key].values(): lint(key,v)

# ---------- lint the data lines, then write ----------
for k,b in B.items():
    for ev,v in b["lines"].items():
        for w,l in (v if isinstance(v,list) else [v]): lint(k,l)
write(["/mnt/project-files/v9-plan/scripts/big_fights",os.path.join(HERE,"big_fights")],"Big fights (the Celestial, Cassius, Wade's duel, the five priests): when each beat plays","PLAY_WHEN.md")
def ser(v): return [{"who":w,"line":l} for w,l in v] if isinstance(v,list) else {"who":v[0],"line":v[1]}
out={"schemaVersion":1,"draft":True,"status":"DRAFT (story thread 12/03): phase beats, event lines and move answers for the big non-Keeper fights",
 "about":"Phase beats are talk cards in Claude/scripts/big_fights/ (gf_*). Event lines here use the same events as boss_fight_lines_v1.json. Move answers name what beats each move, a parry or a dodge or a weave art. Numbers stay in v9-data/data/bosses/*.json.",
 "events":{"parried":"The player parries one of its swings.","broken":"Its break bar fills; it reels for its stagger time.","player_down":"The player is knocked down.","last_quarter":"Below 25 percent health.","phase_2":"The first ward re-form or phase change.","phase_3":"The second re-form or phase change.","ultimate_lands":"Celestial tier 2 only: a power ultimate lands."},
 "bosses":{k:{**{x:y for x,y in b.items() if x!="lines"},"lines":{ev:ser(v) for ev,v in b["lines"].items()}} for k,b in B.items()}}
json.dump(out,open(os.path.join(HERE,"encounters","big_fight_scripts_v1.json"),"w"),indent=1,ensure_ascii=False)
print("bosses",len(B))
