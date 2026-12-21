# The ending cycle's talk files: the Echo's missing-seed lines at the top step, Ramiris's one line, the Unmaking, the Final King,
# the epilogue scenes still to write (Saiya's visit, the vessels, the cold, iron and late variants) and the first line of a New Game+ run.
# Design: Claude/story/Ending_cycle_v1_OPTION.md, Final_boss_Celestial_v1_OPTION.md, World_after_and_New_Game_plus_v1_OPTION.md.
# Seeds and flags follow the systems thread's ascension.json (campaign.awakening.*). Every line is a placeholder for Luna.
from lib import *
import lib
# ---------- The Echo of the First King at the top step, naming a missing seed ----------
conv("a5_echo_missing_trial","The top step, Best not ready: a King's Trial is missing. The game fills {labyrinth} with the first missing one (ascension.json seeds).","say",[
 N("say","The First King","You walked {labyrinth} once. You never went back for what it was hiding.",next="end"),
 N("end","The First King","I didn't either. Don't climb on my mistakes.")],
 "sc_5_05","At the top step if any labyrinth.<id>.trial is missing; plays instead of a5_stair_dark's second line","The First King")
conv("a5_echo_missing_step","The top step, Best not ready: one of the seven own steps is missing ({labyrinth} filled by the game with the labyrinth's name; the virtue is never named, per the hidden-meter rule).","say",[
 N("say","The First King","Seven lines. You've read six. The one you skipped is still waiting, under {labyrinth}.",next="end"),
 N("end","The First King","It's the one you think you don't need. It always is.")],
 "sc_5_05","At the top step if a seed in campaign.awakening's own steps is missing (stands in for the virtues until Oriid's meters)","The First King")
conv("a5_echo_missing_grammar","The top step, Best not ready: Field Grammar is under 100.","say",[
 N("say","The First King","You can see the words. You can't read the sentence yet.",next="where"),
 N("where","The First King","There are pages I hid where only a patient reader would look. One of them is under my own feet.",next="end"),
 N("end","The First King","I could read it all once. I still couldn't climb. Start with the page under my feet.")],
 "sc_5_05","At the top step if Field Grammar is under 100 (fragments .0 to .9, ascension.json)","The First King")
conv("a5_echo_ready","The top step, Best ready: the Echo's last words before the climb. Pride/Humility is his pair (Oriid card 16:25).","say",[
 N("say","The First King","Everything I wrote said I was the last King anyone would need.",next="end"),
 N("end","The First King","Go up. Be the first one who wasn't.")],
 "sc_5_05","At the top step when ending.best_ready, before the two powers are given","The First King")
# ---------- The stalemate: Ramiris steps in (Best, Ascension and Saiya's Ascension). She speaks once ----------
SHAPES={
 "saiya":("Saiya","Her shape, nearly. Saiya's height and the set of her shoulders, the crescent pin a bright point at the collar. Only the face is calm in a way hers never is.","She turns the light at her collar with two fingers, the way Saiya does when she lies. Then she lets it go. She isn't lying."),
 "kaelin":("Kaelin Windreed","Kaelin's shape, made of light. The listening tilt of her head, the shard-cord at her throat, every shard on it lit.","She listens to you before she speaks, the way Kaelin always does. Then she lets the one tilted shard go dark, and you know she's heard enough."),
 "lirael":("Lirael Mossvein","Lirael's shape, made of light. Moss-green at the hems, bare feet that leave tiny shoots of light where they touch nothing.","She kneels for a moment as if there were soil under the stopped sky. There isn't. Something grows anyway."),
 "player":("you","Your own shape, made of light. Your height and your hands, and the way you stand when you are tired.","She looks at you the way you'd look at yourself in still water, if you liked what you saw."),
 "default":(None,"A woman made of light, a head taller than you and broad in the shoulder, plain-faced and patient. She looks like nobody, and like somebody you'd trust to hold a door.","She sets a hand on your shoulder. It's warm. It's the first warm thing up here.")}
for key,(who,form,touch) in SHAPES.items():
    conv(f"a5_ramiris_{key}",f"The stalemate in the stopped world. Ramiris steps in [Oriid Direct - 16:23 - 12/02/2026] as a body of light shaped like the player's female romance [Oriid Direct - 16:43 - 12/02/2026]. This file plays on ws.ramiris.shape={key}"+("" if who else " (no female romance: a slightly larger human in a light body, medium build)")+". Her only line in the game is the same in every shape.","still",[
     N("still","The stopped world","Your strength runs out, and so does its. Neither of you can finish. It knows it is ahead. It always was.",next="turn"),
     N("turn","The stopped world","Then every light you were ever healed by turns at once. Every hearth in the Ring. Every band of green at the edge of the world.",next="form"),
     N("form","The stopped world","The light gathers into someone standing beside you. "+form,next="touch"),
     N("touch","The stopped world",touch,next="her"),
     N("her","Ramiris","You were never alone up here. You only had to come far enough for me to reach you.")],
     "sc_5_05",f"Best only, when tier 3 reaches the stalemate (celestial.json), on ws.ramiris.shape={key}. The Celestial is ended for good after this (Oriid card 16:38)","Ramiris")
# ---------- The Unmaking ----------
conv("a5_unmaking","The Unmaking, the eighth ending: no place answers, or the city is gone, or the seal broke at full strength (ending_cycle.json). Everyone dies; the Celestial wins.","stop",[
 N("stop","Narration","It stops playing.",next="green"),
 N("green","Narration","Through the glass the green goes dark from the edge in. Slowly at first.",next="paper"),
 N("paper","Narration","The floor creases like paper. The window folds. The stair folds. You fold.",next="last"),
 N("last","Narration","You are the last thing that remembers there was a world. Then there's only the remembering.")],
 "sc_5_05","When the Unmaking fires (ending_cycle.json triggers). Sets ws.ending=unmaking, ending.chosen. No Epilogue. The next regression starts","none (narration card)")
# ---------- The Final King ----------
conv("a5_final_king","The Final King: all seven endings seen. The sockets are lit when the player arrives. The Celestial knows them.","lit",[
 N("lit","Narration","The seven sockets are already burning when you come through the door. Each one in a colour you carried here from another life.",next="it"),
 N("it","Narration","Behind the membrane, the thing that has waited since the First War goes very still. It remembers you. All seven of you.",next="go"),
 N("go","Narration","Nobody names the places this time.")],
 "sc_5_05","On entering the window room on a run with ngplus.seen for all seven endings. Replaces a5_moon's naming","none (narration card)")
conv("ep_final_king","The Final King's epilogue: the false moon breaks apart, the dead zones heal, the storm lifts, the regression ends.","sky",[
 N("sky","Narration","The second moon comes apart over the Ring like an eggshell, and the pieces burn up white before they fall.",next="edge"),
 N("edge","Narration","At the edge of the green the storm thins to nothing. Past it, grey land. Then, after a season, a green shoot in the grey.",next="you"),
 N("you","Narration","You wake the next morning. It's the next morning. Not the Festival again. The next morning.",next="end"),
 N("end","The lamp-tender","You did this one already. You don't have to do it again.")],
 "sc_e_06","After ws.ending=final_king, as the last Epilogue scene. No New Game+ follows","The lamp-tender")
# ---------- Epilogue scenes still to write ----------
conv("ep_saiya_visit","Saiya's Ascension: she visits the player once in the last scene and does not stay.","door",[
 N("door","Saiya","She's standing in your doorway at dusk with the light behind her. You can't see her face, and then you can.",next="say"),
 N("say","Saiya","Business is slow up there. Nobody haggles.",options=[O("Stay.","stay"),O("Was it worth it?","worth"),O("Say nothing.","quiet")]),
 N("stay","Saiya","I can't. I'm keeping someone. You know how that goes.",next="go"),
 N("worth","Saiya","Look out the window. Count the lamps. Then ask me again.",next="go"),
 N("quiet","Saiya","She turns the crescent pin at your collar with two fingers, the way she used to when she lied. She isn't lying.",next="go"),
 N("go","Saiya","Keep the cart. Charge too much. Tell them it's for a good cause.")],
 "sc_e_04","Last Epilogue scene on ending.ascender=saiya, at the player's home","Saiya")
for cid,who,lines in [("player","{household}",["You keep reaching for a light that isn't there. Your hand knows before you do.","Your parent sets a lamp on the table and leaves the flint beside it. It takes you three tries. It's the best lamp you've ever lit."]),
 ("rhen","Rhen Windmane",["The storms don't speak to me anymore. I used to smell them coming a day out.","So I watch the sky like everybody else. It's slower. I notice more."]),
 ("kaelin","Kaelin Windreed",["The shards are just glass now. Pretty glass.","I sit with the old women in the Groves and they tell me what the shards used to say. They get it wrong. I don't correct them."]),
 ("lirael","Lirael Mossvein",["The Veil holds itself now. Thinner. It doesn't need me.","I planted your seed by the door. It came up crooked. I like it better that way."]),
 ("saiya","Saiya",["I've got no power left to sell. It's a terrible business model.","The monastery wants me to teach. I told them I'd think about it. I've been thinking about it for a month, every day, on purpose."])]:
    conv(f"ep_vessel_{cid}",f"The Parting or The Watch: the vessel ({cid}) learning to live without their Remiris. The quietest Epilogue scene (Endings v1).","a",[
     N("a",who,lines[0],next="b"),N("b",who,lines[1])],
     "sc_e_03",f"Epilogue on ws.seal.vessel={cid}, after Crown or Council","%s"%who)
conv("ep_afterlight_cold","The Iron Seal's Afterlight: the lamps are lit and cold.","lamps",[
 N("lamps","Narration","The lamps are lit. Every one. Nobody stops to look at them.",next="you"),
 N("you","Narration","She sees you and puts her taper down. She waits until you've passed to pick it up again.")],
 "sc_e_01","Epilogue opening on ws.ending=iron_seal (replaces ep_afterlight)","The lamp-tender")
conv("ep_evening_iron","The Iron Seal's evening: the player rules through the Veiled Flame.","hall",[
 N("hall","Narration","The knights stand when you come in. They always will now.",next="moon"),
 N("moon","Narration","Through the high window, the second moon is black, a hole in the stars. Nobody in the city says it out loud.")],
 "sc_e_03","Epilogue on ws.ending=iron_seal (replaces ep_evening)","none (narration card)")
conv("ep_afterlight_late","Redemption's Afterlight: the lamps relight slowly, district by district, over the post-game.","lamps",[
 N("lamps","Narration","Half the Ring is still dark. She's lighting them one street at a time.",next="ask"),
 N("ask","Narration","She looks at your empty hands a long time, then holds out the taper.",options=[O("Take it.","take"),O("I don't deserve it.","no")]),
 N("take","The lamp-tender","Steady hands. Go on. Just the one. Then come back tomorrow."),
 N("no","The lamp-tender","Nobody asked if you deserved it. I asked if you'd help.")],
 "sc_e_01","Epilogue opening on ws.ending=redemption (replaces ep_afterlight)","The lamp-tender")
# ---------- New Game+: the first line of the next regression ----------
conv("ng_wake","The first line of a New Game+ run: the player wakes on the Festival night again and remembers (the regression).","wake",[
 N("wake","Narration","Lamps going up. Music. Somebody's frying dough. You've been here before.",next="echo"),
 N("echo","Narration","Overhead, the second moon. {echo}")],
 "sc_p_01","First scene of a New Game+ run. {echo} is the line for the last ending reached (new_game_plus.json echoes)","none (narration card)")
lib.write(["act5_endings","/mnt/project-files/v9-plan/scripts/act5_endings"],"Act 5 endings: when each conversation plays","PLAY_WHEN.md")
