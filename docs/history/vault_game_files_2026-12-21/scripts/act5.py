from lib import *
# FINAL DRAFT pass (Claude, 2026-12-02, coordinator relay 22:23Z). The ring tower climb, the Summit memories and Cassius's last words are in spine_final.py -> act5_moon/. Luna owns wording.
conv("a5_tomb_rite","The tomb. Saiya's rite. Major choice row 32.","rite",[
 N("rite","Saiya","I can finish this part. Let me.",options=[
  O("Finish it.","finish",need=["saiya.monastery_early"],set=["dawn.full","saiya.mastered"],heart="good",major=32),
  O("Take Dawnlight as it is.","as_is",set=["dawn.base"],major=32),
  O("Take her Remiris for your own Dawnlight.","take",set=["dawn.full","saiya.remiris_taken"],heart="evil",major=32,adult=True)]),
 N("finish","Saiya","She sings it. It sounds like the song from under the city, the right way round."),
 N("as_is","Saiya","She steps back. As you like. Her hand finds the pin."),
 N("take","Saiya","She doesn't fight. That's the worst part. When it's done she can't stand, and she doesn't speak to you again.")],
 "sc_5_01","In the tomb when Dawnlight is reached, if Saiya is present (saved monastery)","Saiya")
conv("a5_cassius","The door. Cassius. No spare prompt (CANON).","wait",[
 N("wait","Cassius Thorne","Nine hundred years I've waited. Your city wasn't even a name when I started. I can wait through you.",next="names"),
 N("names","Cassius Thorne","Thank you, Ysolde. Thank you, all of you. You were always going to be spent.",next="awake"),
 N("awake","Cassius Thorne","It's awake. You did that.")],
 "sc_5_02","Cassius's fight at the prison door (after a5m_gate): line 1 at the start, line 2 at phase two if any priest was spared, line 3 at phase three","Cassius Thorne")
conv("a5_accounts","The accounts. The city reads back the run.","read",[
 N("read","{household}","The voices name what was kept and what was lost. Your parent speaks last.",options=[O("Listen.","last")]),
 N("last","{household}","Whatever happens up there, you came home every night you could.")],
 "sc_5_03","Before the moon gate; the game reads the accounts before this card","The household parent")
# The ending is an act, never a menu [Oriid Direct - 15:50 - 12/02/2026]. Each ending has a place on the moon and a thing the player does there.
# Progress still decides which places answer (Oriid's 15:46 pick). The places, acts and flags are in Claude/scripts/endings/ending_places.json.
conv("a5_moon","The prison's last room, after Cassius falls. The window reveals that the prison is the false moon and shows the dead planet [Oriid Direct - 16:15 - 12/02/2026]. Companions name the places; nothing is chosen here. Major choice row 33 is made by the act the player does next.","window",[
 N("window","Narration","The far wall is glass, or something like it. Through it hangs a world, black from edge to edge, except for one small green spot.",next="saiya"),
 N("saiya","Saiya","That's us. That green. That's everything.",next="where"),
 N("where","Rhen Windmane","Then we're standing on the second moon. All my life I thought it was the real one.",next="stone"),
 N("stone","Saiya","The white stone by the window is the First King's. He put his hands on it and never took them off.",next="stair"),
 N("stair","Saiya","The stair in the middle has seven sockets. Nobody has ever lit them all.",next="iron"),
 N("iron","Rhen Windmane","And that ring is where Cassius knelt. It's still warm.",next="end"),
 N("end","The window","Take as long as you need. It has waited this long.")],
 "sc_5_05","On entering the prison's last room, after Cassius falls and the two memory rooms (a5m_summit_hall, a5m_summit_offering)","Saiya")
conv("a5_stair_dark","Ascension not ready: a socket takes the cast and lets it go.","dark",[
 N("dark","The stair","The socket takes the flame, holds it for a breath, and lets it go out.")],
 "sc_5_05","Casting into a stair socket without ending.best_ready","none (narration card)")
conv("a5_stair_climb","Ascension, the player climbs. Plays at the top step, before the last two casts.","top",[
 N("top","The Celestial","There is no voice. There is a weight, asking for two of the seven.",next="give"),
 N("give","The stair","Whatever you cast now, you give.")],
 "sc_5_05","At the top of the lit stair, if the player climbs","none (narration card)")
conv("a5_stair_saiya","Ascension, Saiya climbs. Plays when the player hands her the First King's light at the foot of the lit stair.","take",[
 N("take","Saiya","My turn to keep someone.",next="go"),
 N("go","Saiya","Don't follow me up. I'll know if you do.")],
 "sc_5_05","Giving Saiya the First King's light at the foot of the lit stair","Saiya")
conv("a5_vessel_player","The Seal, the player as vessel. Plays as the player sets both hands on the seal stone and holds.","hold",[
 N("hold","{household}","Your parent's voice, from far off, saying the thing they taught you.",next="drain"),
 N("drain","The seal stone","One by one the powers go out of your hands, and the stone takes them.")],
 "sc_5_05","Holding both hands on the seal stone (not on an evil run)","none (narration card)")
conv("a5_vessel_saiya","The Seal, saiya as vessel. Plays when the sworn companion kneels at the seal stone. The seal closes when the player walks out of the ring and leaves them.","kneel",[
 N("kneel","Saiya","I've given before. It's easier the second time.",next="walk"),
 N("walk","The seal stone","The ring closes when you step out of it. You have to be the one who walks away.")],
 "sc_5_05","A sworn saiya kneels at the seal stone (not on an evil run)","Saiya")
conv("a5_vessel_rhen","The Seal, rhen as vessel. Plays when the sworn companion kneels at the seal stone. The seal closes when the player walks out of the ring and leaves them.","kneel",[
 N("kneel","Rhen Windmane","Tell the Clans I rode first.",next="walk"),
 N("walk","The seal stone","The ring closes when you step out of it. You have to be the one who walks away.")],
 "sc_5_05","A sworn rhen kneels at the seal stone (not on an evil run)","Rhen Windmane")
conv("a5_vessel_kaelin","The Seal, kaelin as vessel. Plays when the sworn companion kneels at the seal stone. The seal closes when the player walks out of the ring and leaves them.","kneel",[
 N("kneel","Kaelin Windreed","Remember me right.",next="walk"),
 N("walk","The seal stone","The ring closes when you step out of it. You have to be the one who walks away.")],
 "sc_5_05","A sworn kaelin kneels at the seal stone (not on an evil run)","Kaelin Windreed")
conv("a5_vessel_lirael","The Seal, lirael as vessel. Plays when the sworn companion kneels at the seal stone. The seal closes when the player walks out of the ring and leaves them.","kneel",[
 N("kneel","Lirael Mossvein","Plant something where I was.",next="walk"),
 N("walk","The seal stone","The ring closes when you step out of it. You have to be the one who walks away.")],
 "sc_5_05","A sworn lirael kneels at the seal stone (not on an evil run)","Lirael Mossvein")
conv("a5_iron_ring","The Iron Seal. Plays when an evil-run player sets a group's tokens in Cassius's iron ring.","set",[
 N("set","The iron ring","The sockets close on what you gave them. Somewhere below, the people they belong to stop what they are doing.",next="done"),
 N("done","The iron ring","The strong go into the light one by one. When it's done, the city is quiet.")],
 "sc_5_05","Setting the last token in the iron ring (evil run only)","none (narration card)")
conv("a5_tether_line","Damnation. Plays while an evil-run player pulls on the anchor stone of the tether line.","snuff",[
 N("snuff","The tether line","Through the window, the tethers part one by one, and the green goes dark a district at a time. You can still let go.",next="half"),
 N("half","The tether line","You don't. The seal holds. Behind you, half the city is gone, and so are you.")],
 "sc_5_05","Holding the anchor stone past half the city (evil run only)","none (narration card)")
conv("a5_black_seam","Redemption. Plays when an evil-run player walks into the black seam with empty hands.","walk",[
 N("walk","The black seam","It is cold, and it is very interested in what you brought. You brought nothing.",next="out"),
 N("out","The black seam","When it lets you go, the powers are gone, and you are still here.")],
 "sc_5_05","Walking into the black seam with both hands empty (evil run only)","none (narration card)")
conv("a5_refused","A place that will not answer this player. One line per place, played on touch.","rusted",[
 N("rusted","The iron ring","The ring is rusted shut. It has nothing to say to you.")],
 "sc_5_05","Touching the iron ring, tether line or seam on a run that is not evil","none (narration card)")
conv("ep_afterlight","Afterlight. Relight the Ring.","wick",[
 N("wick","Lamp-tender","You did this one already. Do it again.",options=[O("Light it.","lit",set=["epilogue.ring_relit"])]),
 N("lit","Lamp-tender","She's old now. She watches the flame catch and doesn't say anything else.")],
 "sc_e_01","Epilogue opening in the Ring (not after Damnation); plays when fest.lit_wick, else ep_afterlight_unlit","Lamp-tender",need=["fest.lit_wick"])
conv("ep_crown_council","Crown or Council. Major choice row 34.","stone",[
 N("stone","Temple keeper","The stone chose you once. Will you let it choose again?",options=[
  O("Take the trial. I'll wear the crown.","crown",set=["ws.leader=crown"],major=34),
  O("Refuse, and name someone better.","appoint",set=["ws.leader=appointed"],major=34),
  O("No crown. A council, in the Council Hall.","council",set=["ws.leader=council"],major=34),
  O("Take the crown, and keep the Flame's knives for my enemies.","crown_knives",need=["veiled_flame.invited","!ws.ending=redemption"],set=["ws.leader=crown","crown.knives"],heart="evil",major=34,adult=True)]),
 N("crown","Aldric Sterling","Whatever you pick, I'll hold the door."),
 N("appoint","Temple keeper","He looks almost relieved."),
 N("council","Temple keeper","The Council Hall hasn't been that full since it was built."),
 N("crown_knives","Veiled knight","She bows. The knives are yours. Name them a name and it's done.")],
 "sc_e_02","Epilogue, after Afterlight","Temple keeper")
conv("ep_wade_home","Loose ends. Wade's only line in the game.","door",[
 N("door","Wade Merrick","I'm home.",options=[O("Leave them alone.","gone")]),
 N("gone","Narration","She doesn't say anything. She doesn't let go of him, either.")],
 "sc_e_03","Epilogue, at the Gate Ward Office, only if ws.wade_branch=good","Wade Merrick")
conv("ep_evening","Loose ends. Spend the evening with one person.","who",[
 N("who","Narration","The city is lit. There's one evening left before the work starts again.",options=[
  O("With Saiya.","s",need=["companion.saiya.met","!companion.saiya.dead","!companion.saiya.left","!ending.ascender=saiya"],set=["ws.epilogue.with=saiya"]),
  O("With Rhen.","r",need=["companion.rhen.recruited","!companion.rhen.dead","!companion.rhen.left"],set=["ws.epilogue.with=rhen"]),
  O("With Kaelin.","k",need=["companion.kaelin.recruited","!companion.kaelin.dead","!companion.kaelin.left","!ws.seal.vessel=kaelin"],set=["ws.epilogue.with=kaelin"]),
  O("With Kaelin.","kg",need=["companion.kaelin.recruited","!companion.kaelin.dead","!companion.kaelin.left","ws.seal.vessel=kaelin"],set=["ws.epilogue.with=kaelin"]),
  O("With Lirael.","l",need=["companion.lirael.recruited","!companion.lirael.dead","!companion.lirael.left"],set=["ws.epilogue.with=lirael"]),
  O("At home.","h",set=["ws.epilogue.with=household"])]),
 N("s","Saiya","She leaves the pin on the table between you and doesn't touch it all night."),
 N("r","Rhen Windmane","He drags you up to the Spine roof to watch the weather come in."),
 N("k","Kaelin Windreed","She plays you the memory she's never let anyone hear."),
 N("kg","Narration","She plays you a song she remembers without a Shard to hold it. She misses a note and doesn't mind."),
 N("l","Lirael Mossvein","She's planted something in the Ring. She shows you where."),
 N("h","Narration","Supper is late, and nobody minds.")],
 "sc_e_03","Epilogue, after Crown or Council","none (narration card)")
conv("ep_charter","The Charter answered. The Rabbit Folk, on Best.","whole",[
 N("whole","Elder Irena Havel","The King promised to make us whole. You came to say we already were.")],
 "sc_e_04","Epilogue, at the Listening Well, only if ending=best","Elder Irena Havel")
conv("ep_nomad","The nomad, outside the wall.","edge",[
 N("edge","Tovik Reed","Past that is only what the war left. I've seen it. Nothing to go back to.",options=[
  O("Bring the outskirts in. Make peace.","peace",set=["epilogue.outskirt_peace"]),
  O("Go with him for a while.","go",set=["epilogue.left_again"])]),
 N("peace","Tovik Reed","He whistles twice, which is yes."),
 N("go","Tovik Reed","He hands you a coat without a word.")],
 "sc_e_05","Epilogue, at the main gate looking at the thinned edge storm, on Best","Tovik Reed")
write(["/mnt/project-files/v9-plan/scripts/act5_epilogue","/home/user/oriid-s-obsidian-library/Claude/scripts/act5_epilogue"],"Act 5 and Epilogue: when each conversation plays","PLAY_WHEN.md")
