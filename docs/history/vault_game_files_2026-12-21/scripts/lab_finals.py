# FINAL DRAFT labyrinth talk for Hoarfrost, Volt, Aqua and Thrum (coordinator relay 22:29Z, 12/02/2026).
# Adds what labs.py, trials.py, boss_talk.py and act1.py's Hoarfrost scenes leave out: Echo hints by room (show, never tell;
# Oriid 15:18-15:20 no babying), Keeper arrivals and aftermaths, Edda Lorn's arc, and the sin-side room (the player's own step) with
# its virtue and sin choices. Flags: labyrinth.<power>.own_step=virtue|sin, matching personal_steps.json.
# Minor call (noted): Edda Lorn is the one the Third King swore to; the Rime Bride is the shape the ice made of her waiting.
from lib import *
import lib
def seq(id,comment,lines,scene,when,speaker):
    nodes=[N(f"l{i+1}",w,l,next=(f"l{i+2}" if i+1<len(lines) else None)) for i,(w,l) in enumerate(lines)]
    conv(id,comment,"l1",nodes,scene,when,speaker)
def own(p,virtue,sin,title,intro,ask,vt,vr,st,sr):
    conv(f"lf_{p}_own_step",f"The sin-side room: {title}. The player's own step ({virtue} or {sin}). Sets labyrinth.{p}.own_step.","a",[
     N("a","Narration",intro,next="b"),
     N("b","Narration",ask,options=[
      O(vt,"v",set=[f"labyrinth.{p}.own_step=virtue"],heart="good"),
      O(st,"s",set=[f"labyrinth.{p}.own_step=sin"],heart="evil")]),
     N("v","Narration",vr),N("s","Narration",sr)],
     f"{p.title()}, King's Trial, the second door","Entering the player's own step under the King's Trial","none (narration card)")

# ===== Hoarfrost: the Ice Dungeon (the Third King) =====
seq("lf_hoarfrost_edda_1","Edda's voice in the ice, room 2. Plays only if the player carries her lantern.",[
 ("Edda Lorn","Mind the blue patches. Blue holds. White doesn't. He never could remember which.")],"Hoarfrost","Room 2, with hoar_lantern_carried","Edda Lorn (voice)")
seq("lf_hoarfrost_edda_2","Edda's voice at the fork, room 4. She was the one the Third King swore to.",[
 ("Edda Lorn","Here. He went the short way. I went the long way round, because he asked me to. I thought he'd wait at the bottom.",),
 ("Edda Lorn","He didn't. He was a King by then. Kings are always in a hurry.")],"Hoarfrost","The fork, room 4, with hoar_lantern_carried","Edda Lorn (voice)")
seq("lf_hoarfrost_edda_3","Edda's voice before the Keeper, room 6.",[
 ("Edda Lorn","There's something down there wearing my face. Don't be gentle with it on my account. It isn't me. It's only how long I waited.")],"Hoarfrost","Room 6, before the Keeper, with hoar_lantern_carried","Edda Lorn (voice)")
seq("lf_hoarfrost_hints","Echo hints, first pass. The young Third King and Edda show each room's answer without a word.",[
 ("Echo","Room 3: two figures cross the cracking floor in step. Where they put their feet down together, the ice holds."),
 ("Echo","Room 5: she breathes on a jammed wheel until it frosts. Then it turns as if it had never stuck."),
 ("Echo","Room 6: he leaves her standing on the far ledge and doesn't look back. The ledge holds her for nine hundred years.")],
 "Hoarfrost","One line per room as the player enters rooms 3, 5 and 6","Echo")
seq("lf_hoarfrost_keeper_arrive","The Rime Bride rises. Edda's face in ice, veiled, still waiting.",[
 ("Narration","A bridge of ice runs out over a frozen lake. At its far end, a woman in a veil is standing very still, the way people stand at a door."),
 ("Narration","She is made of ice from the hem up. She has Edda's face, and she is looking past you, at the stair, for someone else.")],
 "Hoarfrost","On entering the Keeper's hall, before bs_keeper_rime_bride_pre_*","Narration")
seq("lf_hoarfrost_keeper_after","After the Rime Bride. The veil is left on the ice.",[
 ("Narration","The veil lies flat on the bridge where she stood. It weighs nothing, and it doesn't melt in your hand."),
 ("Edda Lorn","Thank you. She'd have waited forever. I very nearly did.")],"Hoarfrost","After the Rime Bride falls, before a1_frost_bottom; Edda's line only with hoar_lantern_carried","Narration, then Edda Lorn (voice)")
seq("lf_hoarfrost_edda_trial","The King's Trial: Edda crosses the Bridal Hall with the player, if she was freed.",[
 ("Edda Lorn","This again. He never crossed it. I never got the chance.",),
 ("Edda Lorn","Left foot. Now. Don't hurry. Hurrying was always his trouble.")],"Hoarfrost, King's Trial","At the Bridal Hall bridge, with hoar_lantern_delivered and no companion chosen","Edda Lorn")
own("hoarfrost","Chastity","Lust","the Promise Bridge",
 "A one-person bridge of ice, and across it, someone you held onto without keeping faith with them. They're waiting for you to come and get them.",
 "The bridge melts if you let go of them on the way back.",
 "Carry them across in step, and let them go on the far side.","You set them down on solid ice and step back. They walk away on their own. That was the point.",
 "Freeze them on the bridge so they can never leave.","They stay exactly where you put them, forever. The room lets you go. It isn't pleased with you.")

# ===== Volt: Stormheart (the Fifth King) =====
seq("lf_volt_hints","Echo hints, first pass. The young Fifth King and his Windborne rider.",[
 ("Echo","Room 2: the young King throws a switch, and it falls back. He throws it again and leans on it, and the far gate opens while he holds it."),
 ("Echo","Room 4: the rider walks the copper roots from end to end without stepping off once. Behind her, the roots glow all the way along."),
 ("Echo","Room 6: the King touches the farthest dead pylon. The nearest one hums.")],
 "Volt","One line per room as the player enters rooms 2, 4 and 6","Echo")
seq("lf_volt_keeper_arrive","The Linesman. Under a thunderhead that never moves.",[
 ("Narration","At the end of the pylon field, cables sag between six switches. A figure in a lineman's harness hangs from the highest one with its back to you, mending."),
 ("Rider's echo","He left it broken. Somebody always has to come and finish it.")],
 "Volt","On entering the Keeper's field, before bs_keeper_linesman_pre_*","Narration, then the rider's echo")
seq("lf_volt_keeper_after","After the Linesman. The last switch, finally closed.",[
 ("Narration","The broken switch is still open. You close it. Across the whole highland, every pylon lights at once, and the thunderhead moves for the first time."),
 ("Rider's echo","Nine hundred years. He'd have been embarrassed.")],"Volt","After the Linesman falls","Narration, then the rider's echo")
own("volt","Diligence","Sloth","the Long Line",
 "A single copper line runs out of sight, and at its end is the one thing you left unfinished longest. It's still waiting.",
 "Stop anywhere and the line goes dark and starts again.",
 "Walk it to the end without stopping.","It takes a long time. At the end the thing is finished, and it was smaller than you remembered.",
 "Sit down halfway and let it go dark.","The line goes dark behind you and ahead of you. It's restful. That's how it gets you.")

# ===== Aqua: the Azure Shallows (the Second King) =====
seq("lf_aqua_hints","Echo hints, first pass. The young Second King.",[
 ("Echo","Room 2: the King kneels by a crab with a cracked shell and holds water over it until it mends. The pool it was guarding drains."),
 ("Echo","Room 4: he lies back in the current and lets it carry him through the coral, where walking would have cut him to pieces."),
 ("Echo","Room 6: a small hurt figure with long ears sits by the last door. He looks at it, and keeps walking.")],
 "Aqua","One line per room as the player enters rooms 2, 4 and 6","Echo")
seq("lf_aqua_keeper_arrive","The Drowned Mercy. Sick, and hurting.",[
 ("Narration","Stone basins step down the hall, one below the other, and black water fills every one. In the deepest, a woman sits with her hands pressed over a wound that will not close."),
 ("Narration","She doesn't cry out. She makes a small sound, like a dog that's been kicked.")],
 "Aqua","On entering the Keeper's pool, before bs_keeper_drowned_mercy_pre_*","Narration")
seq("lf_aqua_keeper_after","After the Drowned Mercy. The basins run clear (Keeper Fight Looks, 12/03).",[
 ("Narration","She lies back in the water and closes her eyes. The basins run clear, one after another, all the way down."),
 ("Narration","At the bottom of the deepest basin something with long ears is carved into the stone, curled up, asleep.")],"Aqua","After the Drowned Mercy falls","Narration")
own("aqua","Kindness","Envy","the Wounded Tide",
 "Everything in this room is hurt, and everything in it attacks you. One of them is someone you left hurt while you were looking at what somebody else had.",
 "You can heal it, or you can take what it has.",
 "Heal it, even while it's hitting you.","It stops when it's whole. It looks at you as if it doesn't know what to do with you now.",
 "Take what it has.","You have it now. It's yours, and it's exactly as good as you thought, and it doesn't help.")

# ===== Thrum: Ironroot (the Sixth King, today's King) =====
seq("lf_thrum_hints","Echo hints, first pass. The young Sixth King gives at every door.",[
 ("Echo","Room 2: the young King hums against a split tree until it hums back. A second tree across the clearing answers."),
 ("Echo","Room 4: at a shut door he sets down the only coin he has. The door opens. Later, past it, he finds the coin waiting on a stump."),
 ("Echo","Room 6: he rings a bell once and sits down and waits. A long time later, the forest rings back.")],
 "Thrum","One line per room as the player enters rooms 2, 4 and 6","Echo")
seq("lf_thrum_keeper_arrive","The Bellwright, a 5 m ringer at the great tree's foot (12/03). He speaks in rings.",[
 ("Narration","At the foot of the great tree, three bells hang low in the roots. Under them stands a ringer as tall as three men, rope wound round his burned hands."),
 ("Narration","He stops when he sees you, and waits for you to ring something back.")],
 "Thrum","On entering the Keeper's clearing, before bs_keeper_bellwright_pre_*","Narration")
seq("lf_thrum_keeper_after","After the Bellwright. The forest is quiet for the first time in nine hundred years.",[
 ("Narration","The quiet is so big you can hear your own heartbeat."),
 ("Narration","Then, very softly, one tree rings. Then another. It isn't waiting for an answer this time.")],"Thrum","After the Bellwright falls","Narration")
own("thrum","Charity","Greed","the Thirteenth Door",
 "Twelve doors open as you reach them. The thirteenth won't, unless you give it the thing you use most, just for the length of the room.",
 "It says you'll get it back at the end. Doors say a lot of things.",
 "Give it.","You walk the room without it. At the far end it's waiting on a stump, exactly where you'd hope.",
 "Keep it, and break the door down.","The door breaks. The room behind it is empty, and so is the next one, and the next.")

# ===== Pyre: the Lamp Cellars (built by the First King; the young Fourth King's echo walks it) =====
seq("lf_pyre_first_hand","Pyre, room 1. The First King's hand lights the first lamp, once, and is gone.",[
 ("Narration","A hand made of light reaches out of the dark, cups the wick of the first lamp until it catches, and opens. Then it's gone."),
 ("Narration","The rest of the lamps are cold. So are your hands.")],"Pyre","Room 1, on entry","Narration")
seq("lf_pyre_hints","Echo hints, first pass. The young Fourth King lights exactly one lamp per room.",[
 ("Echo","Room 2: the young man lights one lamp, and the root mat beside it shrinks back from the heat. He walks through the gap it leaves."),
 ("Echo","Room 4: he warms a frozen lock with his hands until it drips, and never lights the pitch pooled under it."),
 ("Echo","Room 6: at the sealed pitch store he stops and laughs, then walks past it.")],
 "Pyre","One line per room as the player enters rooms 2, 4 and 6","Echo")
seq("lf_pyre_keeper_arrive","The Cinder Warden, as in Keeper_fight_scripts_v1: a figure in the ash wearing the fire like a coat.",[
 ("Narration","In the last cellar six braziers burn low round a pit of ash. Something in the ash stands up, wearing the fire like a coat."),
 ("Narration","It turns towards you, and every brazier in the room breathes in.")],
 "Pyre","On entering the Keeper's cellar, before bs_keeper_cinder_warden_pre_*","Narration")
seq("lf_pyre_keeper_after","After the Cinder Warden.",[
 ("Narration","The fire slides off it like a coat dropped on a chair, and inside there is only ash. The braziers stay lit. They don't need it any more."),
 ("First King","One at a time. It's slower. It lasts.")],"Pyre","After the Cinder Warden falls","Narration, then the First King (voice)")
own("pyre","Temperance","Gluttony","the Kept Room",
 "Something you once burned stands in front of you again, whole and lit in every window. Fire is everywhere in this room. It would be very easy.",
 "Using fire on it fails the step. Nothing else in the room minds.",
 "Leave it standing, and walk past it.","It's still standing when you look back. That was the whole test. It felt longer.",
 "Burn it again.","It goes up as fast as it did the first time. The room is warm for a moment, and then colder than before.")

# ===== Draw: the Deep Warren (the First King; the Rabbit Folk's mountains) =====
seq("lf_draw_hesper","Draw, the burrow mouth. Hesper walks the player to the edge of the Warren, and no further.",[
 ("Hesper","Down there, down is a suggestion. Walk the way the walls pull you, and keep your ears open. Yours are very small, so open them wide."),
 ("Hesper","I'll wait here. Somebody should, when someone goes down.")],"Draw","At the burrow mouth (needs rf.state=open)","Hesper")
seq("lf_draw_hints","Echo hints, first pass. The First King, younger, coming down the mountain in winter.",[
 ("Echo","Room 2: a tall man stands sideways on a wall as if it were a floor, and waits until the room agrees with him."),
 ("Echo","Room 4: he stops in total dark and listens. Somewhere ahead water drips. He walks towards it with his eyes shut."),
 ("Echo","Room 6: he kneels at a low door he could have broken. It opens for him because he knelt.")],
 "Draw","One line per room as the player enters rooms 2, 4 and 6","Echo")
seq("lf_draw_listener_arrive","Draw, the bottom. The Last Listener, before lab_draw_listener. No fight.",[
 ("Narration","There is no Keeper at the bottom of the Deep Warren. There's a very old woman in a chair, with her ears laid back, and a second chair across from her."),
 ("Narration","She has heard you coming since the burrow mouth. She points at the empty chair.")],"Draw","On reaching the bottom of the Deep Warren","Narration")
own("draw","Humility","Pride","the Throne Well",
 "The Well climbs past every moment you ever went back and changed. Its walls show them. At the top is a throne carved for the First King, and it's empty.",
 "You could sit in it. Nobody would stop you.",
 "Climb past it and keep going.","Above the throne the Well opens on the mountainside, in daylight. Whoever carved it never got this far.",
 "Sit down.","It fits you perfectly. That's the worst of it. The Well closes over your head like a hand.")

# ===== Dawnlight: the Sunstone Waste and the First King's tomb =====
seq("lf_dawn_hints","Echo hints, first pass. The old First King crosses the Waste.",[
 ("Echo","The Waste, first dune: an old man walks only where the light falls, and stops dead when the shadow of a cloud crosses him."),
 ("Echo","The broken colonnade: he waits in the last strip of sun for the next one to reach him. It takes a long time. He doesn't mind."),
 ("Echo","The tomb door: he opens his hand, and the light he was carrying lies flat on his palm. The door reads it and opens.")],
 "Dawnlight","As the player reaches the first dune, the colonnade and the tomb door","Echo")
seq("lf_dawn_keeper_arrive","The King's Shadow: the First King's own wrath, left in the tomb.",[
 ("Narration","The tomb's hall is lit from one side. On the dark side, something with the First King's shape stands up out of his own shadow."),
 ("King's Shadow","He wanted to end every one of them. Everyone who followed the man who woke it. He never said so. He left that here, with me.")],
 "Dawnlight","On entering the Keeper's hall, before lab_dawn_keeper","Narration, then the King's Shadow")
seq("lf_dawn_keeper_after","After the King's Shadow.",[
 ("Narration","The shadow folds back into the floor the way shadows do at noon. On the far wall, the old man's Echo goes on writing."),
 ("First King","Thank you. I carried it nine hundred years and never once put it down.")],"Dawnlight","After the King's Shadow falls, before lab_dawn_end","Narration, then the First King (voice)")
own("dawnlight","Patience","Wrath","the Unanswered Hall",
 "Every place you ever fell is marked across the floor in light. In the dark between them, things want to fight you. Fighting resets the wait.",
 "The King's Shadow, from the dark: You could end every one of them. Wouldn't that be quicker?",
 "Wait in the light until it's over.","It takes as long as it takes. When the hall finally answers, it's quieter than you thought it would be.",
 "Go into the dark and finish them.","You win every fight. The hall stays exactly as unanswered as before, and now it knows your temper.")

lib.write(["labyrinth_finals","/mnt/project-files/v9-plan/scripts/labyrinth_finals"],"Labyrinth finals (all seven): when each plays","PLAY_WHEN.md")
