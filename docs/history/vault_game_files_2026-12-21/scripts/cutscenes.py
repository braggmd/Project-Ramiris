# Cutscene shot lists for the key story moments, in the game's data/cutscenes format (v9 guides, CUTSCENES.md).
# Run: python3 cutscenes.py. Checks the format limits before writing.
import json, os, re
CASSIUS=dict(kind="robed",height=1.92,shirt="#3A1418",pants="#1E0C0E",hair="#C8C8C8")  # silver, per the cast lineup (art/tools/cast_lineup.html), coordinator correction 12/02
WADE=dict(kind="human",height=1.88,shirt="#6E6A62",pants="#3A3630",hair="#5A3A22")
KATRINA=dict(kind="human",height=1.68,shirt="#2E3A55",pants="#2A2A2A",hair="#3B2A1E")
CHILD=dict(kind="human",height=1.2,shirt="#7A5A3A",pants="#3A3A3A",hair="#4A3020")
TEEN=dict(kind="human",height=1.6,shirt="#7A5A3A",pants="#3A3A3A",hair="#4A3020")
ADULT=dict(kind="human",height=1.78,shirt="#5A4632",pants="#2E2A26",hair="#4A3020")
GUARD=dict(kind="human",height=1.8,shirt="#C9A23A",pants="#7A1E1E",hair="#2A2A2A")
ALDRIC=dict(kind="human",height=1.86,shirt="#D4AF37",pants="#8B1A1A",hair="#8A8A8A")
SHEPHERD=dict(kind="robed",height=1.98,shirt="#6A6A64",pants="#4A4A44",hair="#6A5A4A")
KING=dict(kind="human",height=1.8,shirt="#F2E6C8",pants="#D8CBA8",hair="#F2E6C8")  # an echo: pale, light-coloured stand-in
CIV=dict(kind="human",height=1.72,shirt="#8A7A62",pants="#4A4038",hair="#3A2A1A")
def A(id,base,pos,yaw,**k):
    d={"id":id,**base,"pos":pos,"yaw":yaw}; d.update(k); return d
def S(sec,fov,frm,look=None,to=None,actor=None,who=None,line=None,answer=None,sound=None):
    d={"seconds":sec,"fov":fov,"from":frm}
    if to: d["to"]=to
    if actor: d["look_actor"]=actor
    elif look: d["look"]=look
    if who: d["who"]=who
    if line: d["line"]=line
    if answer: d["answer"]=answer
    if sound: d["sound"]=sound
    return d
CS=[]
def cs(id,title,anchor,scene,when,actors,shots,note):
    CS.append((id,title,anchor,scene,when,actors,shots,note))

cs("cs_p_cascade","The Cascade","plaza_center","sc_p_04","Prologue, straight after festival_speech ends and the horn sounds",
 [A("cassius",CASSIUS,[0,1.5,4.6],180),
  A("guard_a",GUARD,[-3,0,2],90),A("guard_b",GUARD,[3,0,2],270),A("guard_c",GUARD,[0,0,0.5],0),
  A("crowd",CIV,[-10,0,-6],0,count=12,step=[1.7,0,0]),
  A("thralls",dict(kind="thrall"),[-9,0,12],180,count=10,step=[2,0,0])],
 [S(4,60,[0,6,-18],look=[0,1,4],line="Three horn notes cross the square.",sound="story_card"),
  S(3,40,[-9,0.6,8],look=[-9,0,12],line="The grates lift."),
  S(4,45,[0,1.6,-4],to=[0,1.6,-2],actor="cassius",who="Cassius Thorne",line="Thank you, all of you, for coming to see me off."),
  S(3,38,[4,1.4,0],actor="guard_a",line="He steps down. The first Guard falls without a sound."),
  S(2.5,38,[-4,1.4,0],actor="guard_b"),
  S(2.5,38,[0,1.4,-3],actor="guard_c"),
  S(4,70,[0,8,-20],look=[0,1,2],line="Light folds around him, and the Archon is gone.",answer="The crowd: a single scream, then many.")],
 "The kills read as flash and fall. Cult kills block revival, so these three stay dead (canon).")
cs("cs_p_citadel_stair","The Citadel stair","player","sc_p_07","Prologue, when the player child reaches the Spine stair with Katrina",
 [A("child",CHILD,[0,0,0],0),A("katrina",KATRINA,[1,0,-1.5],0),
  A("hunter",dict(kind="thrall"),[-1.5,0,3],180),A("guard",dict(kind="human",label="Gate Guard",height=1.85,shirt="#2B2D3A",pants="#1E2028",hair="#2A2A2A"),[3,0,-4.5],200),A("wade",WADE,[-4,0,6],140)],
 [S(3,55,[3,2,-4],look=[0,1,1],line="A Pack Hunter comes over the rail."),
  S(2,40,[0.6,0.9,1.5],actor="child",line="Teeth close on a small forearm."),
  S(3,45,[-6,1.6,2],actor="wade",line="A knight in filed-off Guard plate takes the stair three steps at a time."),
  S(2.5,50,[2,1.5,0],look=[-1.5,0.6,3]),
  S(6,35,[1.2,1,-0.4],to=[1,1,-0.2],look=[0,0.8,0.5],line="He kneels and holds the wound shut. Two beats longer than he needs to."),
  S(3,45,[0,1.6,-3],actor="wade",line="He stands and turns, then goes back down without a word."),
  S(5,35,[2,1.6,-3.5],actor="katrina",who="Katrina",line="...Wade?")],
 "Wade is silent (canon). The hold-the-wound beat is his tell; the Act 4 door repeats it on the Good branch.")
cs("cs_1_time_skip","The years pass","plaza_center","sc_1_04","The time skip that closes the Prologue, after the household line's last child scene",
 [A("child",CHILD,[0,0,0],0),A("teen",TEEN,[6,0,0],0),A("household",CIV,[-3,0,1],20,count=3,step=[0,0,1.2])],
 [S(5,60,[0,3,-10],actor="child",line="Winter. The lamps come back on one cell at a time.",sound="story_card"),
  S(5,55,[-4,2,-6],look=[-3,1,2],line="The household learns your name and stops asking for your story."),
  S(5,50,[3,2,-8],look=[3,1,0],line="Friends you keep. Rivals you keep closer."),
  S(6,45,[6,1.6,-4],to=[6,1.6,-3],actor="teen",line="The streets are the same. You are not.")],
 "Two bodies stand in for the before and after; the game swaps the player model at the cut.")
cs("cs_1_awakening","The Awakening","player","sc_1_06","Act 1 opens here: when the youth, come of age, puts a hand on the stone in the First King's temple",
 [A("teen",TEEN,[0,0,0],180),A("keeper",CIV,[2,0,-2],310,label="Temple keeper"),
  A("king_hand",KING,[0,0.5,6],180,label="")],
 [S(4,45,[0,1.6,-3],actor="teen",who="Temple keeper",line="Hand on the stone. If nothing happens, you go home and you're no worse."),
  S(3,35,[0.5,1.2,-0.8],look=[0,1,0.4],line="Something happens."),
  S(6,30,[0,1.4,2],to=[0,1.6,3.5],actor="king_hand",line="A man's hand, holding a flame. It points west, to the Crowns, and it is shaking."),
  S(4,60,[0,3,-6],look=[0,1,8],line="The Aetherium Observatory, small on the ridge."),
  S(4,40,[1.5,1.6,-1.5],actor="teen",who="Temple keeper",line="So. He's chosen you. I'm sorry.")],
 "Oriid 12/02 15:21: the First King starts the player with fire. The hand is the only part of him shown.")
cs("cs_1_pyre_gate","The oven door","player","sc_1_07","Act 1, the first time the iron oven door under the observatory opens",
 [A("teen",TEEN,[0,0,0],0)],
 [S(4,50,[2,1.4,-3],look=[0,1.2,2],line="An iron oven door, cold for nine hundred years, opens warm."),
  S(5,70,[0,1.6,2],to=[0,1.6,6],look=[0,0,30],line="Behind it, pitch-dark caves and root tunnels under a buried sky."),
  S(4,45,[1,1.6,-2],actor="teen",line="A place made by a King, and it feels like it grew here.")],
 "The pocket-world reveal (Labyrinth stories v2). Each labyrinth gets the same three-shot shape; the others reuse this file with their own lines.")
cs("cs_1_second_cascade","The Second Cascade","plaza_center","sc_1_12","Act 1, as Choke 2 begins in the plaza",
 [A("warden",dict(kind="thrall"),[0,0,14],180,label="Warden"),
  A("wave",dict(kind="thrall"),[-11,0,18],180,count=12,step=[2,0,0]),
  A("teen",TEEN,[0,0,0],0),A("household",CIV,[-2,0,-1],0,count=4,step=[1.3,0,0])],
 [S(4,65,[0,7,-14],look=[0,1,14],line="The grates again. Bigger this time."),
  S(4,40,[0,1,8],actor="warden",line="A Warden drives them, a wolf in a commander's coat, quiet as a held breath."),
  S(5,50,[-4,1.6,-4],look=[-1,1,-1],line="The household steps up beside you. Some of them, the ones the Compass brought."),
  S(3,45,[1,1.6,-3],actor="teen")],
 "Who stands in the household row is read from the Compass before the cut (Moment 1).")
cs("cs_2_open_map","Stone on the road","player","sc_2_02","Act 2, the first time the player passes the healing band's edge",
 [A("adult",ADULT,[0,0,0],0),A("statues",dict(kind="human",height=1.75,shirt="#ECEAE4",pants="#ECEAE4",hair="#ECEAE4"),[-3,0,8],200,count=3,step=[2.5,0,1.5])],
 [S(5,70,[0,4,-8],look=[0,0,30],line="Grass to the horizon, and the White Wall of the edge storm beyond it."),
  S(5,40,[-1,1.6,5],look=[-1,1,9],line="Three travellers on the road, white stone in their last steps."),
  S(5,45,[1,1.6,-2],actor="adult",line="Out here the city's light does not reach. Death keeps its shape.")],
 "White stone figures stand in for calcified bodies (Death note). They stay in the world after the cut.")
cs("cs_2_spine_gate","The Spine gate","world","sc_2_14","Act 2, as Choke 3 begins at the Spine gate",
 [A("shepherd",SHEPHERD,[0,0,30],180,label="Radomir Kessel"),
  A("beasts",dict(kind="thrall"),[-12,0,22],180,count=12,step=[2,0,0]),
  A("guards",GUARD,[-8,0,0],0,count=8,step=[2,0,0]),A("aldric",ALDRIC,[0,0,-2],0)],
 [S(5,70,[0,12,-10],look=[0,0,22],line="Beasts in a line from the grass to the gate."),
  S(4,38,[2,1.8,24],actor="shepherd",line="Behind them, a big man walks, scratching a hunter's head."),
  S(5,40,[0,1.8,26],actor="shepherd",who="Radomir Kessel",line="Easy now. Easy. There's plenty for everyone."),
  S(4,45,[2,1.7,-5],actor="aldric",who="Aldric",line="Whatever you pick, I'll hold the door."),
  S(3,55,[0,2,-8],look=[0,1,10])],
 "The choice (hold or counter-charge) is a talk after the cut, Moment 3.")
cs("cs_3_warrenkin_gate","The Warrenkin gate","player","sc_3_06","Act 3, on reaching the top of the Frostshatter climb",
 [A("adult",ADULT,[0,0,0],0),A("elder",CIV,[0,0,6],180,height=1.45,shirt="#B8B0A0",pants="#8A8070",hair="#E8E4DC",label="Warrenkin elder"),
  A("warrenkin",CIV,[-4,0,8],180,count=6,step=[1.6,0,0],height=1.4,shirt="#A89C88",pants="#7A6E5E")],
 [S(5,75,[0,6,-12],look=[0,2,10],line="Snow, and a door in the mountain no taller than a child."),
  S(4,50,[3,1.4,4],look=[0,1,8],line="Faces at every gap in the rock. Long ears, still as stones."),
  S(5,38,[0,1.3,3],actor="elder",who="Warrenkin elder",line="You climbed a long way to stand at a door.")],
 "Hands straight into `act3/a3_warrenkin.json`.")
cs("cs_3_bell","The bell","world","sc_3_13","Act 3, at the Citadel bell, before the Vow talk",
 [A("adult",ADULT,[0,30,0],0),A("aldric",ALDRIC,[2,30,1],250)],
 [S(5,65,[0,10,-40],look=[0,30,0],line="The Citadel bell has rung for every King."),
  S(5,40,[-2,31.6,-3],look=[0,31,1],line="Its lever pulls two ways. Shelter, or Strike."),
  S(4,45,[3,31.6,-1],actor="aldric",who="Aldric",line="Pull it when you're ready. The city will hear it either way.")],
 "Moment 4, the Vow. The choice is the talk that follows.")
cs("cs_4_counter_starts","The counter starts","player","sc_4_01","Act 4, the moment after the bell is rung",
 [A("cassius",CASSIUS,[0,-40,0],0),A("ranks",dict(kind="robed"),[-8,-40,4],180,count=10,step=[1.6,0,0]),
  A("listener",CIV,[6,0,6],200,height=1.4,shirt="#A89C88",pants="#7A6E5E",label="")],
 [S(4,60,[0,-37,-10],actor="cassius",line="Far below the city, in the core."),
  S(5,38,[0,-38.2,-2],actor="cassius",who="Cassius Thorne",line="We have been patient for nine hundred years. Begin."),
  S(3,60,[-8,-38,0],look=[0,-39,4],answer="The ranks: \"Begun.\""),
  S(5,35,[6.5,1.3,4],actor="listener",line="In Warrenrow, a Listener lifts her head. She hears it first.")],
 "If `ws.rf.state` is not open, cut the last shot; nobody hears it first.")
cs("cs_4_seal_break","The seal breaks","plaza_center","sc_4_06","Act 4, when Choke 4 ends at the plaza door",
 [A("adult",ADULT,[0,0,0],0),A("wade",WADE,[2,0,1],330)],
 [S(4,60,[0,2,-8],look=[0,30,60],line="Above the plaza, the moon."),
  S(6,30,[0,1.5,-6],look=[0,60,120],line="A white line runs slowly across it from end to end."),
  S(5,75,[0,20,-30],look=[0,1,0],line="Every lamp in the city flickers at once."),
  S(4,45,[1,1.6,-3],actor="adult")],
 "Wade stands at the player's side only on the Good branch; hide him otherwise.")
cs("cs_4_late_key","The late key","player","sc_4_08","Act 4, right after cs_4_seal_break, in the nearest cleared labyrinth",
 [A("adult",ADULT,[0,0,0],0),A("king_hand",KING,[0,0.6,3],180)],
 [S(4,50,[2,1.6,-3],look=[0,1,3],line="A cleared labyrinth, lit again."),
  S(5,32,[0.4,1.2,1.5],actor="king_hand",line="The First King's hand, without his face. It holds out a key and says nothing."),
  S(5,60,[0,3,-6],look=[0,1,20],line="Every door you closed opens one more time.")],
 "The second pass opens: King's Trials and personal steps (Labyrinth stories v2).")
cs("cs_5_tomb","The Sunstone Waste","player","sc_5_01","Act 5, the first time the NW temple floor opens",
 [A("adult",ADULT,[0,0,0],0),A("echo",KING,[0,0,40],180)],
 [S(5,70,[0,2,-4],look=[0,0,60],line="Under the temple, a desert under a slow sun."),
  S(6,30,[0,1.6,30],actor="echo",line="Far off, a figure of light stands at the tomb's mouth, waiting."),
  S(4,45,[1.5,1.6,-2],actor="adult",line="The First King's last labyrinth. He kept the light for the end.")],
 "Dawnlight is gained inside. If Saiya's rite was saved, her full-form scene plays in the tomb.")
cs("cs_5_door","The door","world","sc_5_02","Act 5, entering the core for the last fight",
 [A("cassius",CASSIUS,[0,0,10],180),A("priests",dict(kind="robed"),[-4,0,14],180,count=5,step=[1.6,0,0]),A("adult",ADULT,[0,0,0],0)],
 [S(5,60,[0,4,-6],look=[0,1,10],line="The core. The light here is old and thin."),
  S(4,55,[-4,1.5,9],look=[0,1,14],line="Behind him, the priests who lived. Kneeling."),
  S(6,35,[0,1.9,6],actor="cassius",who="Cassius Thorne",line="You're late. I'm glad. I've had time to think about what to say."),
  S(4,45,[1,1.6,-2],actor="adult")],
 "The priest row's count is the number of living priests (0 to 5: the five fingers, the Vestal is cut); the game sets it before the cut.")
cs("cs_5_accounts","The accounts","plaza_center","sc_5_03","Act 5, after Cassius falls, before the moon gate",
 [A("adult",ADULT,[0,0,0],0),A("crowd",CIV,[-10,0,6],180,count=14,step=[1.5,0,0])],
 [S(5,70,[0,10,-16],look=[0,0,4],line="The city, counting what it has left."),
  S(5,50,[-6,1.6,2],look=[-4,1,6],line="Who lived. Who didn't. Every name is read."),
  S(5,45,[0,1.6,-3],actor="adult",line="The labyrinths you finished. The Grammar you learned. The moon is still up there.")],
 "The game reads back leaders left, King's Trials and Grammar percent as captions over shots 2 and 3.")
cs("cs_5_moon_gate","The moon gate","player","sc_5_04","Act 5, when Dawnlight touches the gate",
 [A("adult",ADULT,[0,0,0],0)],
 [S(4,45,[2,1.6,-3],look=[0,2,4],line="The gate is a line of light with a hole in it."),
  S(6,35,[0,1.6,-1],look=[0,2,6],line="Dawnlight fills the hole. The line is whole for the first time in nine hundred years."),
  S(5,80,[0,2,-2],look=[0,60,100],line="Then it opens.")],
 "The seal is light, so Dawnlight opens it. With Draw, the crossing is easier (play).")
cs("cs_5_celestial","The prison","player","sc_5_05","Act 5, entering the moon prison",
 [A("adult",ADULT,[0,0,0],0)],
 [S(6,90,[0,3,-6],look=[0,20,60],line="Inside, it is hollow, and something vast is chained in the dark."),
  S(6,30,[0,1.6,-1],look=[0,25,60],line="It does not look at you. You don't matter to it yet."),
  S(4,45,[1.5,1.6,-2],look=[0,1.6,0])],
 "Oriid: the Celestial hates humanity and notices the player only when they matter. No line from it here.")
cs("cs_ep_home","Home","player","Epilogue, Good branch","Epilogue, only if Wade lived on the Good branch",
 [A("katrina",KATRINA,[0,0,3],180),A("wade",WADE,[0,0,-3],0)],
 [S(5,50,[4,1.6,0],look=[0,1.5,0],line="The Gate Ward Office, at the end of a long day."),
  S(4,40,[0,1.6,1],actor="wade",line="He takes off his helm."),
  S(4,35,[0,1.6,-1],actor="katrina",line="She stops straightening papers."),
  S(5,35,[0.5,1.8,0.5],actor="wade",line="He hangs his helm on the hook by the door, where it used to hang.")],
 "Wade's only spoken line in the game (Character bible).")

# ---------- The ending cycle: one cutscene per ending (Claude/story/Ending_cycle_v1_OPTION.md). Anchor 'player': the act's commit point.
SAIYA=dict(kind="robed",height=1.66,shirt="#2E2E36",pants="#2A2440",hair="#EDEDED")
RHEN=dict(kind="human",height=1.82,shirt="#7A5A3A",pants="#4A3A2A",hair="#3A2A1A")
LAMPT=dict(kind="human",height=1.62,shirt="#8A6A3A",pants="#4A3A2A",hair="#B8B0A0")
VEIL=dict(kind="human",height=1.84,shirt="#2A2A2A",pants="#1A1A1A",hair="#2A2A2A")
cs("cs_end_ascension","Ascension","player","sc_5_05","ending.cycle=ascension: after a5_ramiris_<ws.ramiris.shape>, as the Celestial is ended for good [Oriid via card - 16:38 - 12/02/2026]",
 [A("player",ADULT,[0,0,0],0)],
 [S(5,70,[0,3,-10],look=[0,8,20],line="In the stopped sky, every healing light you ever used turns the same way at once."),
  S(4,40,[2,1.6,-3],actor="player",line="Beside you, light takes a shape you know. You put your hand into the light, and a hand you know closes over it."),
  S(6,90,[0,30,-60],look=[0,40,200],line="The thing that waited since the First War comes apart like wet paper.",sound="story_card"),
  S(5,60,[0,1.6,-6],look=[0,30,100],line="Time starts again. Through the window, the second moon goes clear."),
  S(6,75,[0,4,-14],look=[0,20,120],line="Then it fades. One moon over the green. The green is a little wider than it was.")],
 "The player ascended: five powers left. The Epilogue is seen through people who knew them.")
cs("cs_end_saiya","Saiya's Ascension","player","sc_5_05","ending.cycle=saiyas_ascension: after a5_stair_saiya and the blink (a5c_saiya_ascend_after)",
 [A("saiya",SAIYA,[0,10,18],180),A("player",ADULT,[0,0,0],0)],
 [S(4,45,[1.5,1.6,-3],actor="saiya",line="She takes the lamp from your hands and doesn't look back."),
  S(5,60,[0,6,4],look=[0,12,22],line="She climbs. Each lit step goes out behind her."),
  S(1.5,50,[0,1.6,-2],look=[0,12,22],line="You blink."),
  S(5,50,[0,11,19],look=[0,11.5,20],line="A crescent pin on the top step, still warm."),
  S(6,80,[0,4,-14],look=[0,30,120],line="Through the glass, a long tear in the planet's sky, and a new scar on the Reach. The second moon fades.")],
 "The player keeps all seven powers. Gives item.saiya_pin.")
cs("cs_end_watch","The Watch","player","sc_5_05","ending.cycle=the_watch: the last power goes out under the player's hands at the seal stone",
 [A("player",ADULT,[0,0,0],0)],
 [S(5,35,[0.8,1.2,-1],look=[0,1,0.6],line="Your hands on the stone. The light goes out of them one colour at a time."),
  S(4,55,[0,2,-6],actor="player",line="The last one leaves. The stone is warm under your palms, the way it was warm under his."),
  S(6,80,[0,3,-12],look=[0,30,60],line="Through the window, a fine white line closes across the sky of the planet."),
  S(5,60,[0,1.6,-4],actor="player",line="You take your hands off the stone. It lets you.")],
 "The player as vessel: no powers after. Keeps the sword.")
cs("cs_end_parting","The Parting","player","sc_5_05","ending.cycle=the_parting: the player steps out of the ring and leaves the companion vessel kneeling",
 [A("vessel",RHEN,[0,0,2],180),A("player",ADULT,[0,0,0],0)],
 [S(5,45,[2,1.6,0],actor="vessel",line="They kneel inside the ring and set their hands on the stone."),
  S(4,40,[0,1.6,-3],actor="vessel",line="They say one thing to the stone, too quietly for you to hear."),
  S(4,55,[-2,1.6,-2],actor="player",line="You step out of the ring. That is the whole of it."),
  S(6,80,[0,3,-12],look=[0,30,60],line="A fine white seam closes on the second moon. They're still kneeling when it's done. Then they stand up, smaller.")],
 "The vessel lives without powers and stays. Actor RHEN is a stand-in: swap per ws.seal.vessel.")
cs("cs_end_redemption","Redemption","player","sc_5_05","ending.cycle=redemption: the third step inside the black seam",
 [A("player",ADULT,[0,0,0],0)],
 [S(4,50,[0,1.6,-4],actor="player",line="Empty hands. The seam lets you in."),
  S(5,35,[0,1,-1.5],actor="player",line="Every power you ever took goes out of you, and everything you did with them goes with it."),
  S(5,75,[0,3,-12],look=[0,30,60],line="The second moon closes with a grey seam. Neither black nor white."),
  S(5,60,[0,1.6,-5],actor="player",line="You walk back out. It's colder. You're still here.")],
 "No powers after. Heart reads neutral; the Records stay.")
cs("cs_end_iron","The Iron Seal","player","sc_5_05","ending.cycle=iron_seal: the last token of a set in Cassius's iron ring",
 [A("player",ADULT,[0,0,0],0)],
 [S(4,35,[0.6,1,-1],look=[0,1,0.5],line="The last token goes in. The ring takes it like a mouth."),
  S(5,60,[0,2,-6],actor="player",line="Somewhere under the green, the people it stood for stop at once."),
  S(6,80,[0,3,-12],look=[0,30,60],line="The second moon goes black. A hole in the stars."),
  S(4,45,[1.5,1.6,-3],actor="player",line="The ring cools. It has what it wanted. So do you.")],
 "Evil run. The player rules through the Veiled Flame. Adult content flag (major choice 33).")
cs("cs_end_damnation","Damnation","player","sc_5_05","ending.cycle=damnation: after the bloody route's fight, the player dies (Damnation canon)",
 [A("player",ADULT,[0,0,0],0)],
 [S(5,70,[0,3,-12],look=[0,30,100],line="The green goes dark one district at a time. Each one pays for a blow you strike outside time."),
  S(5,90,[0,30,-60],look=[0,40,200],line="It breaks under the weight of everyone you spent."),
  S(4,50,[0,1.6,-4],actor="player",line="Time starts again. Half the lamps don't."),
  S(5,40,[0.5,1,-1.5],actor="player",line="Your light goes out last. The save ends here.",sound="story_card")],
 "No Epilogue, no post-game. New Game+ can still start from it.")
cs("cs_end_unmaking","The Unmaking","player","sc_5_05","ending.cycle=the_unmaking: after a5_unmaking (ending_cycle.json triggers). FINAL DRAFT",
 [A("player",ADULT,[0,0,0],0)],
 [S(4,60,[0,1.6,-6],look=[0,12,72],line="Behind the glass, it stops playing."),
  S(5,75,[0,3,-12],look=[0,30,100],line="Through the window the green goes dark from the edge in. Slowly at first, the way a page browns."),
  S(5,85,[0,20,-40],look=[0,10,120],line="The Ring. The Spine. The Festival stalls, still strung with paper flags. One district at a time."),
  S(5,90,[0,10,-30],look=[0,10,40],line="The room creases like a page. The window folds over the stair. The stair folds over you."),
  S(4,40,[0,1.6,-3],actor="player",line="You are the last thing that remembers there was a world."),
  S(4,30,[0,1.6,-1.5],actor="player",line="Then there's only the remembering. Then it wakes you, and you're small again.",sound="story_card")],
 "FINAL DRAFT. Everyone dies; the Celestial wins. The next regression starts at ng_wake.")
cs("cs_end_final_king","The Final King","player","sc_5_05","ending.cycle=the_final_king: after a5_ramiris_<ws.ramiris.shape> and cel_last_word, on a run with all seven endings seen. FINAL DRAFT",
 [A("player",CHILD,[0,0,0],0)],
 [S(5,60,[0,1.4,-6],look=[0,6,20],line="Seven sockets burning in seven colours, carried here from seven lives."),
  S(5,90,[0,30,-60],look=[0,40,200],line="It doesn't fight long. It has lost to you six times, and it remembers every one."),
  S(4,50,[0,1.4,-4],actor="player",line="You're small this time. You were always going to finish it small."),
  S(6,80,[0,3,-14],look=[0,30,120],line="The second moon comes apart like an eggshell, and the pieces burn up white before they fall."),
  S(6,85,[0,5,-16],look=[0,10,140],line="Through the glass, the black world greys at the edges of the green. Then the grey softens, and the green keeps going."),
  S(5,80,[0,40,-80],look=[0,0,300],line="Out past the Reach, the edge storm thins to mist, and lifts."),
  S(4,45,[0,1.4,-3],actor="player",line="Tomorrow will be the next morning. Only the next one, and then the one after.")],
 "FINAL DRAFT. The actor is CHILD because a seventh life can end as a child (Oriid 16:38); swap to the player's body. No New Game+ follows.")

# ---------- added 2026-12-04 (story thread): Stone Day, the act 2 to 3 turn, the five priest falls, Cassius falls, the window ----------
PRIEST=dict(kind="robed",height=1.8,shirt="#4A3A3A",pants="#2A2020",hair="#5A4A3A")
cs("cs_1_stone_day","Stone Day","player","sc_1_06","Act 1, arriving in the temple yard on Stone Day, before at1_queue",
 [A("teen",TEEN,[0,0,0],0),A("queue",TEEN,[-3,0,6],90,count=8,step=[0,0,1.2],label=""),A("keeper",CIV,[2,0,12],180,label="Temple keeper")],
 [S(5,75,[0,6,-14],look=[0,8,30],line="The First King's temple, on the mountain side above the city, older than anything in it."),
  S(4,45,[-6,1.6,3],look=[-3,1.2,9],line="Stone Day. Everyone who came of age this year waits in one long, nervous line."),
  S(4,35,[1,1.6,8],look=[2,1,12],line="At the end of it, a plain grey stone. Most people feel nothing. Most people go home.")],
 "Canon A9 (Oriid 12/03): Act 1 opens at the temple. Establishes the yard so at1_queue and cs_1_awakening have a place.")
cs("cs_3_six_faces","Six faces","world","sc_3_01","The Act 2 to 3 turn: the morning after the Spine gate holds, at the Council Hall board",
 [A("adult",ADULT,[0,0,0],0),A("aldric",ALDRIC,[1.5,0,2.5],210),A("crowd",CIV,[-6,0,1],60,count=8,step=[0,0,1.2])],
 [S(4,60,[0,4,-8],look=[0,2,4],line="The gate held. The morning after, the Council Hall's board is covered in paper."),
  S(5,30,[0,1.8,2],look=[0,1.8,4.2],line="Six faces, drawn by people who saw them close. Five hands, and the man who moves them."),
  S(5,40,[2.5,1.7,0.5],actor="aldric",who="Aldric",line="Bring me any of them. Breathing, if you can. The city wants to see them answer."),
  S(4,45,[1,1.6,-2],actor="adult",line="The whole board is yours now. The roads are open.")],
 "Act 3, the open board, starts here. 'Breathing, if you can' sets up the take-or-kill choice each hunt ends on.")
FALLS=[("almoner","Ysolde Varn, the Almoner","The Almoner kneels in the relief hall among the cots she emptied.",
        "Her ledger falls open. Every name in it was somebody she gave away.","I fed them. Every one of them. Ask anyone. I fed them first."),
       ("shepherd","Radomir Kessel, the Shepherd","The Shepherd goes down on one knee among the pens, crook across his lap.",
        "He whistles for the packs. Nothing comes. Nothing ever came for him.","They followed me. They followed me. ...They followed something."),
       ("mender","Baltasar Ondrák, the Mender","The Mender sits down hard against his own tanks. The sludge in them has gone still.",
        "He looks at his hands for a long time, the way his patients looked at theirs.","It was supposed to heal them. Why won't it heal me?"),
       ("reader","Konstantin Ruhl, the Reader","The Reader kneels, and the stolen pages slide out of his coat across the floor.",
        "Years of the city's Field Grammar, copied in a careful hand. He reaches for them anyway.","Not finished. I was nearly finished. One more page."),
       ("chandler","Mathilde Saur, the Chandler","The Chandler's hand falls from the valve. One by one, the lights she rationed come back up.",
        "She watches them brighten, counting under her breath, as if they still cost her.","Wasteful. All of it. Do you know what that light costs?")]
for pid,who,a,b,line in FALLS:
    cs(f"cs_hunt_{pid}_fall",f"The {pid.title()} falls","player",f"the {pid} hunt",f"When the {pid} hunt is won (encounter end), before ec_hunt_{pid}_iron or _lantern",
     [A("adult",ADULT,[0,0,0],0),A("priest",PRIEST,[0,0,4],180,label=who)],
     [S(4,55,[3,2.5,-3],look=[0,0.8,4],line=a),
      S(5,35,[0.8,1.2,2.5],look=[0,0.6,4.2],line=b),
      S(4,40,[0,1.4,2.2],actor="priest",who=who.split(",")[0],line=line),
      S(3,45,[-1.5,1.6,-1.5],actor="adult")],
     "A priest kneels when beaten (Cassius later spends kneeling spared priests). The take-or-kill choice is the talk after; the last shot holds on the player for it. Never shows a wound (Oriid 12/02).")
cs("cs_5_cassius_falls","Cassius falls","world","sc_5_02","Act 5, when Cassius dies at the door, before cs_5_accounts",
 [A("cassius",CASSIUS,[0,0,10],180),A("adult",ADULT,[0,0,6],0),A("warden",dict(kind="thrall",height=2.2),[0,30,200],180,label="")],
 [S(5,40,[2,1.2,8],actor="cassius",line="Nine hundred years. He goes down slowly, as if he has to remember how."),
  S(4,30,[0,1.0,7.5],look=[0,0.9,10],line="His candle gutters. Nothing feeds it now."),
  S(5,70,[0,32,190],actor="warden",line="Far off, on a wall nobody watches, a Warden stands very still. Then the strings let go, and it falls with him."),
  S(4,45,[1,1.6,4],actor="adult",line="The door behind him is open. It always was.")],
 "Cassius falls in every ending; every Warden still alive falls with him (Warden rivals v1). Shot 3 is any living Warden's spot in the world; with none alive the game skips it.")
cs("cs_5_window","The window","world","sc_5_05","Act 5, the first step into the great hall with the window, after cs_5_celestial and before a5_moon",
 [A("adult",ADULT,[0,0,0],0)],
 [S(5,85,[0,3,-6],look=[0,12,60],line="The last hall is one great room, and one whole wall of it is window."),
  S(6,70,[0,2,10],look=[0,-40,400],line="Through it, a world. It is black from edge to edge, still and wet, like a burned page."),
  S(6,30,[0,1.8,12],look=[-20,-60,400],line="Except one small green place, lit like a coal in ash. You know its shape. It's home."),
  S(4,45,[1.2,1.6,-1],actor="adult",line="Behind you, something very large turns its attention toward you. Only slightly.")],
 "Oriid 16:15 12/02: the final room has a giant window showing the planet, dead and black except the one green haven. The player did not know they had gone to a moon until now.")

BAD=[re.compile(r"\bcombo\b",re.I),re.compile(r",\s*not\s+\w+",re.I),re.compile(r"\bnot\s+\w+,\s*but\b",re.I)]
dirs=["/mnt/project-files/v9-plan/scripts/cutscenes","/home/user/oriid-s-obsidian-library/Claude/scripts/cutscenes"]
for d in dirs: os.makedirs(d,exist_ok=True)
rows=[]
for id,title,anchor,scene,when,actors,shots,note in CS:
    assert anchor in ("plaza_center","player","world")
    ids={a["id"] for a in actors}
    tot=sum(s["seconds"] for s in shots); assert tot<=90,(id,tot)
    for s in shots:
        assert 0.2<=s["seconds"]<=20 and 20<=s["fov"]<=110,(id,s)
        if "look_actor" in s: assert s["look_actor"] in ids,(id,s)
        for t in [s.get("line",""),s.get("answer","")]:
            for b in BAD: assert not b.search(t),(id,t)
    for a in actors: assert a.get("count",1)<=24
    obj={"id":id,"title":title,"draft":True,"anchor":anchor,"actors":actors,"shots":shots}
    body=json.dumps(obj,indent=2,ensure_ascii=False)
    body="{\n  // [DRAFT - Claude] "+scene+". "+note+"\n"+body[2:]
    for d in dirs: open(os.path.join(d,id+".json"),"w").write(body+"\n")
    rows.append(f"| `{id}.json` | {scene} | {when} | {len(shots)} shots, {tot:g} s |")
md=["# Cutscenes: when each plays","","[DRAFT - Claude] Shot lists for the key story moments, in the format of `data/cutscenes/` (v9 guides, `CUTSCENES.md`). Staging, colours and positions are placeholders for GW and the art thread; words are Luna's to replace. `festival_speech` (the Archon speaks) already ships in the build and is not repeated here.","","Play from code with `await Cutscene.Play(root, player, \"<id>\");`. Only `story_card` is used as a sound, because it is the one id in the format guide; the wanted cues are listed below for the audio pass.","","| File | Scene | When it plays | Length |","|---|---|---|---|"]+rows+["","## Wanted sound cues (not in the files yet)","","- `cs_p_cascade`: three horn notes, grate clank, the teleport fold.","- `cs_p_citadel_stair`: a hunter's laugh cut short.","- `cs_1_awakening`: a low flame breath on the hand shot.","- `cs_4_seal_break`: one long crack, then every lamp's hum dropping together.","- `cs_5_moon_gate`: a single held note as the line closes.","- `cs_ep_home`: silence. No music under Wade's line.","","## Staging notes","","- Anchors are `plaza_center`, `player` or `world`. Scenes away from the plaza use `player`, so they stage wherever the player stands; `cs_2_spine_gate`, `cs_3_bell` and `cs_5_door` use `world` with placeholder positions that GW moves onto the real level.","- Actor kinds are only `human`, `robed` and `thrall`. Hybrids use `thrall`. The First King's echo is a pale `human`. Statues are a white `human`.","- Some shots have no `line` and hold on a face. If the checker requires a line on every shot, give those shots `\"line\": \"\"`."]
for d in dirs: open(os.path.join(d,"PLAY_WHEN.md"),"w").write("\n".join(md)+"\n")
print(len(CS),"cutscenes")
