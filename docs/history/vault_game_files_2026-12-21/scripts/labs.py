from lib import *
def seq(id,comment,lines,scene,when,speaker):
    nodes=[N(f"l{i+1}",w,l,next=(f"l{i+2}" if i+1<len(lines) else None)) for i,(w,l) in enumerate(lines)]
    conv(id,comment,"l1",nodes,scene,when,speaker)
seq("lab_pyre_echo","Pyre Echo. The Fourth King, nineteen.",[("Narration","A young man made of light lights one lamp, exactly one, and laughs at how easy it is."),("Narration","At the sealed pitch store he laughs again and walks past it."),("Wall plaque","He came back for it later.")],"Pyre","Echo room, after Walk room 6","Echo, then Wall plaque")
seq("lab_pyre_echo_burned","Pyre Echo variant if the player burned the store.",[("Narration","At the blown ledge the echo stops, and looks at it for a long time, before walking on.")],"Pyre","In room 6, if pyre_store_burned","Echo")
seq("lab_pyre_keeper","Cinder Warden. A construct with no voice.",[("Cinder Warden","The lamp-head turns toward the braziers, and every one of them flares.")],"Pyre","Keeper fight start","Cinder Warden")
seq("lab_hoar_echo","Hoarfrost Echo. The Third King and the one he swore to.",[("Narration","Two figures of light walk in step from the entrance."),("Narration","At the fork, she takes the long path. He takes the short one, alone."),("Narration","At the bottom, only he arrives."),("Wall plaque","He came back for no one.")],"Hoarfrost","The fork, room 4, and the bottom","Echo, then Wall plaque")
seq("lab_hoar_keeper","Rime Bride. She repeats the player.",[("Narration","She raises her hand when you raise yours, a beat late."),("Narration","When the pattern breaks, she cracks from the hand that couldn't follow.")],"Hoarfrost","Line 1 at fight start, line 2 when the copy pattern breaks","Rime Bride")
seq("lab_volt_echo","Volt Echo. The Fifth King and his rider.",[("Narration","A young King tests every switch twice. A Windborne rider walks beside him."),("Narration","At the last switch he tests it a third time. It fails. He walks away and leaves it broken."),("Wall plaque","The seal is thinnest here. It has been since his reign.")],"Volt","Echo room after room 6; sets the Act 4 weak-point marker in code","Echo, then Wall plaque")
seq("lab_volt_keeper","Linesman. No voice.",[("Linesman","Long arms reach for the broken switch you just opened, and close it again.")],"Volt","Keeper fight start","Linesman")
seq("lab_aqua_echo","Aqua Echo. The Second King.",[("Narration","A King kneels in the shallows and heals a wounded rival, and they walk on together."),("Narration","At the last door he looks back at a small hurt figure with long ears. He walks out."),("Wall plaque","In his reign the Charter was ignored.")],"Aqua","Echo room before the last door","Echo, then Wall plaque")
seq("lab_aqua_keeper","The Drowned Mercy. Sick, not evil.",[("Drowned Mercy","A huge pale shape rises. Black runs from five sores along its side. It isn't angry. It's hurting.")],"Aqua","Keeper fight start; Saiya's bark bk_saiya plays after if present","Drowned Mercy")
seq("lab_thrum_echo","Thrum Echo. The Sixth King, the living King, young.",[("Narration","A young man gives at every door. Everything they ask."),("Narration","At the end his gifts come back, and he looks at them for a long time."),("Wall plaque","He is old now.")],"Thrum","Echo room after room 6","Echo, then Wall plaque")
seq("lab_thrum_keeper","Bellwright. It speaks in rings.",[("Bellwright","A ring, low. Another, higher. It's waiting for an answer."),("Bellwright","The last ring dies away, and the tree is quiet for the first time in nine hundred years.")],"Thrum","Line 1 at fight start, line 2 on defeat","Bellwright")
seq("lab_draw_echo","Draw Echo. The First King kneels to the first hundred.",[("Narration","A tall man kneels in front of a hundred small figures with long ears."),("Narration","He asks them something. None of them answer. Then one steps forward."),("Listener","Thirty grandmothers back. She said yes.")],"Draw","Echo room after room 6","Echo, then Listener")
seq("lab_draw_listener","The Last Listener. Not a fight. The player hears her to the end; leaving resumes it; sets labyrinth.draw.cleared when done in code.",[
 ("Last Listener","Sit. It's a long one. I'm the last who was taught his voice, so I'll do it properly."),
 ("Last Listener","He came down the mountain in winter. He was taller than anyone. He knelt anyway."),
 ("Last Listener","He said: I need people who can hear the seal breathe. It will change you, and I can't change you back."),
 ("Last Listener","A hundred said yes. Their ears grew. Their children were born hearing."),
 ("Last Listener","He wrote a Charter. Half of it is in your city. The other half is here, in me."),
 ("Last Listener","He promised to come back and make us whole. He never came."),
 ("Last Listener","For a long time we were angry. Then we weren't. We can hear the whole world breathing. Who'd give that back?"),
 ("Last Listener","There. That's the second half. Carry it carefully.")],"Draw","The bottom of the Deep Warren","Last Listener")
seq("lab_dawn_echo","Dawnlight Echo. The First King writing the seal.",[("Narration","An old man writes, very slowly, in light."),("Narration","He stops mid-word. He waits and listens for something that doesn't come."),("Narration","He doesn't finish. He stays, still waiting, for the whole fight.")],"Dawnlight","The Keeper's room, before the fight","Echo")
seq("lab_dawn_keeper","The King's shadow: the First King's own wrath, left in the tomb (Cult and the Shadow v2).",[
 ("King's shadow","You've been waiting all your life. So did he. Look where it got him."),
 ("King's shadow","Stop. Let it open. Everything rests, after."),
 ("King's shadow","Patience is only surrender with better manners.")],"Dawnlight","One line per phase, spoken in the dark parts of the light cycle","King's shadow")
seq("lab_dawn_end","Dawnlight. The echo finishes one line.",[("Narration","The old man writes one more word, and fades."),("Wall plaque","The moon gate is open.")],"Dawnlight","After the King's shadow falls","Echo, then Wall plaque")
TR={"pyre":"Light only what you need. Let nothing fall.","hoar":"Keep the promise all the way down.","volt":"All of it. No shortcuts.","aqua":"Harm nothing.","thrum":"Give first. Wait for the rest.","draw":"Walk in the dark. Listen.","dawn":"Make your own light. Nobody is coming."}
for k,l in TR.items():
    seq(f"lab_{k}_trial_door",f"King's Trial door, {k}. One line in the First King's voice.",[("First King",l)],k.title(),"At the King's Trial door after the late key","First King (voice)")
write(["/mnt/project-files/v9-plan/scripts/labyrinths","/home/user/oriid-s-obsidian-library/Claude/scripts/labyrinths"],"Labyrinth Echo, Keeper and Trial door scenes: when each plays","PLAY_WHEN.md")
