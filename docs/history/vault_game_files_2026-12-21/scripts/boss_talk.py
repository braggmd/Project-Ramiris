# Boss and Keeper encounter scripts for the 17 fights in v9-data/data/bosses (the Celestial has its own sin games in bosses/celestial.json).
# Per boss: a pre-fight line with good and evil Heart variants, one bark per phase tied to the move each phase adds (boss data addMove),
# a bark when the adapting ward turns, and the end: defeat, or for priests the caught-after-the-chase choice (onWin kill / onLetGo spare).
# Keepers' fight-start lines stay in labyrinths/ (lab_<id>_keeper); Cassius's three lines stay in act5_epilogue/a5_cassius.
# Design: Claude/story/Boss_encounter_scripts_v1_OPTION.md. Every line is a placeholder for Luna.
from lib import *
import lib
GOOD="ws.heart.band=good|ws.heart.band=absolute_good"; EVIL="ws.heart.band=evil|ws.heart.band=absolute_evil"
B=[
 # id, speaker, kind, pre, pre_good, pre_evil, {move: bark}, ward_turn, end (defeat line, or caught tuple for priests)
 ("hunt_shepherd","Radomir Kessel, the Shepherd","priest",
  "Mind the pens. Everything in them is mine, and I look after what's mine.",
  "You let them out. All my beasts. You think kindness is a key. It's a leash with the other end in your hand.",
  "You'd make a good herd-keeper. You already count people like stock.",
  {"crook_bind":"Down. Down. Good.","release_warden":"Go on, then. Fetch.","herd_call":"Come home, all of you. Come home to me.","chain_hulk":"Hold him. Hold the big one. He listens to chains."},
  "No. Not that. Try something you don't know.",
  ("I fed them. Every one. Who'll feed them now?","Let them go to someone who'll keep them."," He laughs, and it turns into coughing. They'd only find another shepherd.","He looks at the pens a long time before he limps away. You hear him counting under his breath.")),
 ("hunt_almoner","Ysolde Varn, the Almoner","priest",
  "Sit. You look hungry. Everyone who comes to me is hungry.",
  "You give too. I've watched you. We're the same, except I finish what I start.",
  "You take. That's honest, at least. Most people take and call it charity.",
  {"ledger_call":"Your name's in my book. Everyone's name is in my book.","hostage_bind":"Look who's holding my hand. Do you still want to swing?","alms_storm":"Have it. Have all of it. Choke on it.","debt_chain":"Everything I gave you, I want back. With interest."},
  "Generous. You keep trying the same gift.",
  ("I gave them to the rite because I loved them. You'll never understand.","Your book is closed. Go and be hungry somewhere else.","She smiles. I'll find new names.","She tears a page from her ledger and hands it to you. Your name. She walks away without it.")),
 ("hunt_reader","Konstantin Ruhl, the Reader","priest",
  "Quiet. I'm on the last line of a very long page.",
  "You read the old texts and stopped where they hurt. I never stop.",
  "You read only what serves you. A clean mind. I almost envy it.",
  {"read_clause":"Clause four. You can't do that here. It's written.","copy_power":"Ah. So that's how it's spelled.","seal_word":"Stay. The word says stay.","unwrite":"I'll take you out of the sentence."},
  "Read you already. Write something new.",
  ("There was one more line. I nearly had it.","Go and finish your page somewhere far from here.","He doesn't hear you. He's already reading something else.","He picks up his book and walks off reading. He trips on the threshold and doesn't look up.")),
 ("hunt_chandler","Mathilde Saur, the Chandler","priest",
  "Every crystal has a cost. I keep the account. You're running a deficit.",
  "You give power away to strangers. Someone has to pay for that charge.",
  "You'd put out half the city if it balanced your books. Good. I'll take your shift.",
  {"lamps_out":"Mains off. Savings start now.","false_dawn":"Morning. Doesn't it look real?","wick_lash":"Cut the line.","light_drink":"I'll have that back. Every drop."},
  "Pay for it in the same coin and you'll go bankrupt.",
  ("Power was never free. You'll learn that in the dark.","Go. Balance your own books.","She checks the ledger even now. The figures still add up. They always did.","She closes the ledger and leaves it on the floor. That's the first thing she's ever left behind.")),
 ("hunt_mender","Baltasar Ondrák, the Mender","priest",
  "Shh. Shh. You're in a sickroom. Lower your voice, they're healing.",
  "You've healed people. Then you know. Sometimes it has to hurt first.",
  "You break things to see how they work. We're colleagues.",
  {"skirler_flock":"There, my darlings. Go and see the visitor.","regrow_warden":"Up you get. You're not finished.","sludge_spray":"It's medicine. Open wide.","stitch":"Hold still. This is the delicate part."},
  "That's not how you treat a patient.",
  ("I only ever wanted them to be well.","Go and heal something. Properly, this time.","He folds his hands. They haven't finished healing.","He takes off his apron and lays it over the nearest tank, like a blanket.")),
 ("army_wade","Wade Merrick (gesture card)","army",
  "Wade raises his sword in a knight's salute, and waits for you to answer it.",
  "Wade's salute is slower than usual. His helm is turned to you a moment longer.",
  "Wade doesn't salute. He sets his feet and waits.",
  {"formation_call":"Wade lifts a fist, and every cultist behind him locks shields."},
  "Wade adjusts his grip. He's seen this before.",
  "Wade goes down on one knee. Not beaten. Kneeling."),
 ("archon_cassius","Cassius Thorne","archon",
  "(His three fight lines are in act5_epilogue/a5_cassius; this pre-line plays only if the player reaches the landing with no priest alive.) You came alone. Good. I've no one left to send.",
  "You saved so many of them. Did any of them thank you?",
  "We would have understood each other, long ago. Perhaps we still do.",
  {"first_war_blade":"This edge has met better than you. It has been patient with all of them.","priest_pattern":"My fingers used to do this. You've met them.","seal_pull":"The seal is listening. Shall we let it hear something?","celestial_mantle":"It's waited longer than I have. Let it see you."},
  "Again? I have all the time in the world. You have very little.",
  "So. Someone younger. Thank you for coming to see me off."),
 ("hunt_thunderhoof","Thunderhoof herd bull (narration card)","beast",
  "The herd bull lowers his horns. The grass round his feet is scorched in a circle where the Cult censer smokes.",
  "He snorts, and for a heartbeat his eyes clear. Then the censer smoke rolls over him again.",
  "He smells the fight on you, and the whole herd shifts behind him.",
  {"thunderhoof_charge":"The ground jumps. He's coming."},
  "His hide crackles. The storm's fed him.",
  "The bull goes still. The herd stands round him and doesn't leave."),
 ("hunt_azure_drake","Azure Drake (narration card)","beast",
  "The drake rises out of the Veils with black running from its gills. It's looking for the bell.",
  "It hesitates when it sees your hands. Maybe it remembers being clean.",
  "It smells the bell on you, and turns.",
  {"azure_drake_charge":"It dives under the skiff. The water goes dark."},
  "The water round it closes like a fist.",
  "It sinks slowly, and the black leaves it like smoke from a snuffed wick."),
 ("keeper_cinder_warden","The Cinder Warden","keeper",
  None,
  "You lit only what you needed. That's rare. I'll still test you.",
  "You burned your way here. I'm made of what you burned.",
  {"lamp_slam":"Down comes the lamp.","drink_fire":"Mine. All of it.","brazier_relight":"Again. Light it again.","cinder_rush":"Ash and ember!"},
  "Your flame feeds me now. Find another way.",
  "Go up the stair. Light only what you must."),
 ("keeper_rime_bride","The Rime Bride","keeper",
  None,
  "You kept your word on the way here. Keep it in here too.",
  "You've broken every promise you made. I can smell the cracks.",
  {"mirror_step":"Where you step, I step.","ice_lance":"Hold.","copy_cast":"Your own power. Does it feel like a promise?","frost_veil":"Can you find me? Can you keep looking?"},
  "That one's mine now. Promise me something new.",
  "It's done. It's kept. Take it with you."),
 ("keeper_linesman","The Linesman","keeper",
  None,
  "You finished the long jobs. The Fifth King's men didn't.",
  "You leave things half done. So did he. You'll fit right in down here.",
  {"line_whip":"Mind the line.","arc_jump":"Live wire!","switch_flip":"Off. On. Your move.","ring_surge":"Full load. Stand clear."},
  "Wrong circuit. Try again.",
  "The line holds. Finish the rest."),
 ("keeper_drowned_mercy","The Drowned Mercy","keeper",
  None,
  "You came to heal me. Few do. Fewer can.",
  "You came for what I guard. Take a breath. It'll be your last dry one.",
  {"undertow":"Under. Come under.","sore_burst":"It hurts. It hurts. Make it stop.","tide_wall":"The sea says no.","drown_hold":"Stay with me. Stay down here."},
  "That only stirs the black in me.",
  "Clean. I'd forgotten what clean felt like. Thank you."),
 ("keeper_bellwright","The Bellwright","keeper",
  None,
  "You keep time with others. Ring with me.",
  "You hoard every note for yourself. The bell won't ring for that.",
  {"toll":"One.","double_toll":"One. Two.","rattle_wave":"Feel it in your teeth.","silence":"Now. Listen to the nothing."},
  "Off the beat. Again.",
  "The last ring fades. Somewhere in the trees, the Sixth King's story ends."),
 ("keeper_kings_shadow","The King's Shadow","keeper",
  None,
  "You waited for the light to come round. He never could.",
  "You struck first. So did he. Every time.",
  {"shadow_step":"Behind you.","crown_fall":"Kneel to the crown.","eclipse":"No light. Just us.","last_order":"End it. That was the order. End it."},
  "That won't reach me twice.",
  "The light finds the floor. It's quiet now. He can sleep."),
 ("keeper_last_listener","The Last Listener","listener",
  None,
  "You walked in quietly. You listened. Sit with me.",
  "You came in loud. Sit anyway. Everyone gets told.",
  {},
  None,
  "That's all of it. Now someone up there knows."),
]
for bid,who,kind,pre,pg,pe,moves,ward,end in B:
    sp=who
    if pre and kind!="archon":
        conv(f"bs_{bid}_pre",f"{bid}: the pre-fight line.","l",[N("l",who,pre)],"Boss talk","At the arena door, before the fight",sp)
    if pre and kind=="archon":
        conv(f"bs_{bid}_pre",f"{bid}: pre-line, only when no priest is alive (Overtime won).","l",[N("l",who,pre.split(") ",1)[1])],"Boss talk","At the moon door landing, no priest alive, before a5_cassius",sp)
    conv(f"bs_{bid}_pre_good",f"{bid}: Heart variant, good band. Plays before the fight (after the pre-line or the lab_*_keeper start line).","l",[N("l",who,pg)],"Boss talk",f"Before the fight on {GOOD}",sp)
    conv(f"bs_{bid}_pre_evil",f"{bid}: Heart variant, evil band.","l",[N("l",who,pe)],"Boss talk",f"Before the fight on {EVIL}",sp)
    for i,(mv,line) in enumerate(moves.items()):
        conv(f"bs_{bid}_{mv}",f"{bid}: bark for phase {i} (the move it adds: {mv}).","l",[N("l",who,line)],"Boss talk",f"The first time {mv} is used (phase {i})",sp)
    if ward:
        conv(f"bs_{bid}_ward",f"{bid}: bark when the adapting ward re-forms against the power that broke it.","l",[N("l",who,ward)],"Boss talk","Each ward re-form (stg_ward_turn), at most once per phase",sp)
    if kind=="priest":
        last,letgo,kill,gone=end
        conv(f"bs_{bid}_caught",f"{bid}: caught at the end of the chase (withdraws at 25 percent). Kill sets campaign.priest.dead.<id>; let go sets campaign.priest.spared.<id> (Cassius brings spared priests back at the door).","l",[
         N("l",who,last,options=[O("End it.","kill",set=[f"campaign.priest.dead.{bid.split('_')[1]}"]),O(letgo,"go",set=[f"campaign.priest.spared.{bid.split('_')[1]}"],heart="good")]),
         N("kill",who,kill.strip()),N("go",who,gone)],"Boss talk","At the end of the priest's chase",sp)
    else:
        conv(f"bs_{bid}_defeat",f"{bid}: the defeat line.","l",[N("l",who,end)],"Boss talk","On defeat (for the Drowned Mercy, either way of winning; for the Last Listener, the end of the story)",sp)
lib.write(["boss_talk","/mnt/project-files/v9-plan/scripts/boss_talk"],"Boss and Keeper talk: when each line plays","PLAY_WHEN.md")
