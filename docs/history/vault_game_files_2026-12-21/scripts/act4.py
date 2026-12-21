from lib import *
# FINAL DRAFT pass (Claude, 2026-12-02, coordinator relay 22:23Z). Cassius's Act 4 scenes (a4c_rooftop, a4c_seal_break) are in spine_final.py -> act5_moon/. Luna owns wording.
conv("a4_counter_starts","The Counter Starts. The bell is heard below.","listen",[
 N("listen","Listener","Someone's singing down there. Old words.",options=[O("What are they singing?","what",set=["clock.on"])]),
 N("what","Listener","A name, over and over. I don't know whose. It's very old.")],
 "sc_4_01","Right after the bell, if ws.rf.state=open (otherwise the game plays the song alone, with set clock.on in code)","Listener")
conv("a4_district_warden","District Price. Every delay has a face.","held",[
 N("held","District warden","We held as long as you said. You said a day.",options=[
  O("I'm here now. Show me the gap.","go",set=["district.hold_started"]),
  O("I can't come. Send word to the Guard.","word",set=["district.sent_word"])]),
 N("go","District warden","The far wall. Bring light if you've got any."),
 N("word","District warden","Word. Right. He turns back to the dark street.")],
 "sc_4_02","When a district slides from tense to locked down and the player is near it; the game names the district","District warden")
conv("a4_district_price","District Price, Moment 5. Which district to shield first. Major choice row 28.","choose",[
 N("choose","Aldric Sterling","I have men for one district before dark. Tell me which.",options=[
  O("The poorest one. They've got nothing else.","poor",set=["ws.shield_first=poor"],heart="good",road="lantern",major=28),
  O("The key route. If it falls, they all fall.","route",set=["ws.shield_first=route"],road="iron",major=28),
  O("Whoever pays the Guard most for it.","sold",set=["ws.shield_first=sold"],heart="evil",major=28,adult=True)]),
 N("poor","Aldric Sterling","He counts exits on the map, then nods. Warrenrow. I'll hold the door."),
 N("route","Aldric Sterling","The Veinworks road. Sensible. Cold, but sensible."),
 N("sold","Aldric Sterling","He stares at you. Then a House steward steps out from behind him with a purse.")],
 "sc_4_02","At the Citadel war table, first night of the Clock","Aldric Sterling")
conv("a4_infected_district","Unknown Pressure, Moment 6. The infected district. Major choice row 29.","report",[
 N("report","Lirael Mossvein","Go. I'll keep it out of the trees. Don't make me keep it out of you.",next="choose"),
 N("choose","Narration","The infection has a whole street. People are still in the houses.",options=[
  O("Cleanse it, house by house.","cleanse",set=["ws.infected=cleansed"],heart="good",road="lantern",major=29),
  O("Clear the houses, then burn the street.","burn_after",set=["ws.infected=burned_after"],road="iron",major=29),
  O("Burn it now, with them inside.","burn_now",set=["ws.infected=burned_with"],heart="evil",major=29,adult=True)]),
 N("cleanse","Narration","It takes all night. By dawn the street is grey and quiet and alive."),
 N("burn_after","Narration","The last family is out when the first roof catches."),
 N("burn_now","Narration","It's quick. The infection stops at the firebreak. So does everything else.")],
 "sc_4_04","When the infection takes its first full street; Lirael's line plays only if she is holding the Veil","Lirael Mossvein, then the district warden")
conv("a4_edge_prisoner","The edge Moment, Radiant side. Major choice row 30.","beg",[
 N("beg","Cult prisoner","Please. Before he spends me. Do it yourself, it's kinder.",options=[
  O("No. You'll live through this.","refuse",set=["edge.prisoner_refused"],heart="good",major=30),
  O("Walk away.","walk",set=["edge.walked"],major=30)]),
 N("refuse","Cult prisoner","He sobs and then slowly stops. The guards take him somewhere Cassius can't reach."),
 N("walk","Narration","Behind you he's still asking.")],
 "sc_4_05","The edge Moment on a good-leaning run (the game picks this or the envoy by the Heart's drift)","Cult prisoner")
conv("a4_edge_envoy","The edge Moment, Hollow side. Major choice row 30.","offer",[
 N("offer","Cassius's envoy","The Almoner's ledger. Every debt in the city. For one name. Anyone you like.",options=[
  O("Give him a name.","trade",set=["edge.traded_innocent"],heart="evil",major=30,adult=True),
  O("Walk away.","walk",set=["edge.walked"],major=30)]),
 N("trade","Narration","He writes it down with a neat hand, then looks up. \"Thank you.\" He says the name back to you."),
 N("walk","Cassius's envoy","He bows, as if you'd said yes.")],
 "sc_4_05","The edge Moment on an evil-leaning run","Cassius's envoy")
conv("a4_door_katrina","Choke 4, before the door. Katrina.","warn",[
 N("warn","Katrina","If he's still in there, he'll know your face.",options=[O("Then I'll make sure he sees it.","go")]),
 N("go","Katrina","She straightens your collar like a clerk fixing a page.")],
 "sc_4_06","At the plaza door before Choke 4","Katrina")
conv("a4_wade_door","Choke 4. Wade. Major choice row 31. The branch is set in code from wade.thread; these options play after the fight.","after",[
 N("after","Wade Merrick","He's down on one knee. He doesn't raise the sword again.",options=[
  O("Give him your hand. Take him home.","home",need=["wade.thread_told"],set=["ws.wade_branch=good"],heart="good",major=31),
  O("Let him walk away.","away",set=["ws.wade_branch=ugly"],major=31),
  O("Finish the duel.","duel",need=["!wade.thread_told"],set=["ws.wade_branch=bad"],major=31),
  O("He yielded. Kill him anyway.","kill",set=["ws.wade_branch=killed"],heart="evil",major=31,adult=True)]),
 N("home","Wade Merrick","He takes your hand. Then he turns and stands beside you, facing the door."),
 N("away","Wade Merrick","He lowers the sword, and walks out of the Ring on foot. He doesn't look back."),
 N("duel","Wade Merrick","He stands. One more exchange, then it's over."),
 N("kill","Wade Merrick","He doesn't fight it. Across the plaza, someone screams his name.")],
 "sc_4_06","When Wade's health breaks in Choke 4","Wade Merrick (gesture card)")
conv("a4_overtime","Overtime. Rhen on the bike line.","ride",[
 N("ride","Rhen Windmane","Their wagons are on the old road, making for the gate. Ride.",options=[O("Ride.","go",set=["overtime"])]),
 N("go","Rhen Windmane","He's already ahead of you, laughing into the wind.")],
 "sc_4_07","When every priest but Cassius is dead and the bell's count ends","Rhen Windmane, or the outskirts scout")
conv("a4_overtime_won","Overtime won. The Cult's cargo is stopped short of the city.","a",[
 N("a","Rhen Windmane","Their wagons are in the ditch and their drivers are walking home. Not bad for a city rider.")],
 "sc_4_07","At the race's end if the player won","Rhen Windmane")
conv("a4_overtime_lost","Overtime lost [Oriid via card - 17:20 - 12/02/2026]: a district pays. The cargo gets through, and the district at the route's end starts the District Price dark. Sets ws.overtime_lost.","a",[
 N("a","Rhen Windmane","They got through. I watched their wagons go in under the gate and I couldn't do a thing about it.",next="b"),
 N("b","Rhen Windmane","Whatever they were carrying, it's in the city now. Look at the lights down there. One district's already gone dark.")],
 "sc_4_07","At the race's end if the player lost; sets ws.overtime_lost","Rhen Windmane")
# Pacing fix P4 (2026-12-03): two breaths between the six King's Trial pairs, so the second pass has a rhythm. Spacer A opens the second wave of three.
conv("a4_between_doors_a","Between the doors, A. The bell hums after the first three Trials. Sets trials.wave2, which opens the Aqua, Thrum and Draw Trials.","hum",[
 N("hum","Bell-keeper","It hasn't stopped since the sky opened. Not ringing. Humming, down in the rope.",options=[
  O("What does it say?","say")]),
 N("say","Bell-keeper","Three more places answer it now. The sea, the root and the well. I never heard them before the line.",options=[
  O("I'll go.","go",set=["trials.wave2"])]),
 N("go","Bell-keeper","Come back and tell the city it was worth it.")],
 "sc_4_09a","In the city, after two of the first three King's Trials (Pyre, Hoarfrost, Volt) are passed, at the Citadel bell","Bell-keeper")
conv("a4_between_doors_b","Between the doors, B. A breath before the tomb. No flags set.","last",[
 N("last","{speaker}","That is six doors. There is one more, and it isn't in the city. It's under the old tomb in the northwest. Nobody has been in since the First King lay down.",options=[
  O("I know.","know"),
  O("Then why am I going?","why")]),
 N("know","{speaker}","Then you know what you're carrying."),
 N("why","{speaker}","Because the last door asks for light that is your own. Nobody can lend it.")],
 "sc_4_09b","In the city, after two of the second three King's Trials (Aqua, Thrum, Draw) are passed; speaker is Rhen if travelling with the player, else a Spire gate keeper","Rhen Windmane, or a Spire gate keeper")
write(["/mnt/project-files/v9-plan/scripts/act4","/home/user/oriid-s-obsidian-library/Claude/scripts/act4"],"Act 4: when each conversation plays","PLAY_WHEN.md")
