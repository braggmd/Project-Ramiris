# Rabbit Folk side quests in the Verge (quests thread, tools/gen_rabbit_quests.py, q_rf_sq_*): their talk. 2026-12-04.
# Canon held: the Rabbit Folk were ordinary humans, made in desperation by the First King for the first war; some lost
# more of their humanity than others; the Warren's order favours the more human; distrust runs both ways.
# Each quest opens on quest.rf_sq_<q>.met and closes on quest.rf_sq_<q>.told (the quests thread's steps). Fights play
# qd_<enc>_in / _after through EncounterStage. Names are DRAFT: the storekeeper is Hobb here, because Old Brannoch is
# already the Ice Range cutter (region quest); please rename him in the quest goal.
import os, re, sys, json
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import N, O, conv, write, BAD, no_three
HERE=os.path.dirname(os.path.abspath(__file__)); ROOT=os.path.dirname(HERE)
X=BAD+[re.compile(p,re.I) for p in [r"\bfavou?r",r"\bcolou?r\b",r"\bposture\b",r"\bcombo\b",r"\blamp-?bearer\b",r"\bblood\b",r"\b(north|south|east|west)",
  r"\b(temperance|chastity|diligence|kindness|charity|humility|patience)\b",r"\b(Celestial|prison|vessel|Unknown|Ramiris|Wade|regression|moons?)\b",
  r"\b[\w']+,\s+[\w']+,\s+(and\s+|or\s+)?[\w']+\b"]]
ERR=[]; L=[]; NA="Narration"
def lint(fid,t):
    try:
        for b in X: assert not b.search(t),(fid,t,b.pattern[:20])
        no_three(fid,t); assert len(t)<=170,(fid,len(t),t)
    except AssertionError as e: ERR.append(e.args)
def talk(fid,q,comment,seq,when,who,need=None,opts=None,ends=None):
    """seq: (who,line) pairs; opts: options on the last line, each O(text, goto=<end key>); ends: {key: [(who,line)...]}"""
    nodes=[]
    for i,(w,t) in enumerate(seq):
        lint(fid,t); last=i+1==len(seq)
        nodes.append(N(f"n{i}",w,t,next=None if last else f"n{i+1}",options=opts if last else None))
    for o in opts or []: lint(fid,o["text"])
    for k,ls in (ends or {}).items():
        for j,(w,t) in enumerate(ls):
            lint(fid,t); nodes.append(N(k if j==0 else f"{k}{j}",w,t,next=f"{k}{j+1}" if j+1<len(ls) else None))
    conv(fid,comment,"n0",nodes,"talk "+q,when,who,need=need); L.append((fid,q))
def fight(enc,q,where,ins,after,who_in=NA,who_after=NA):
    talk(f"qd_{enc}_in",q,f"Lead-in for {enc} ({where}).",ins,f"As {enc} starts",who_in)
    talk(f"qd_{enc}_after",q,f"After {enc}.",after,f"Once {enc} is won or spared",who_after,need=[f"encounter.{enc}.won|encounter.{enc}.spared"])
GATE=["labyrinth.rabbit_way"]

# ---- Winter Stores (q_rf_sq_stores)
talk("qd_rf_sq_stores_open","q_rf_sq_stores","Hobb at the Warren's storehouse.",
 [(NA,"A long queue in the cold. At the front a storekeeper weighs out grain, and the scoops get smaller the further down the queue he looks."),
  ("Hobb","Don't look at me like that. I know what I'm doing. Straighter backs get fuller scoops. Those are the rules."),
  ("Hobb","I didn't make them. I hate them. And there isn't enough to go round whichever way I scoop."),
  ("Hobb","Bring meat up the mountain and I'll have something to argue with.")],
 "At the Warren storehouse once the rabbit way is open","Hobb",need=GATE,
 opts=[O("I'll bring meat.","a",set=["quest.rf_sq_stores.met"])],ends={"a":[("Hobb","Good. Then we'll see who it goes to.")]})
talk("qd_rf_sq_stores_turn","q_rf_sq_stores","Turn-in: the player decides how the meat is shared.",
 [("Hobb","Meat. Real meat. ...Now the hard part. The rules say it goes to the front of the queue."),
  (NA,"At the back of the queue a woman with a hare's face and a child's hand in hers looks at the floor.")],
 "With meat in the pack, after the open talk","Hobb",need=["quest.rf_sq_stores.met"],
 opts=[O("Start at the back of the queue.","back",set=["quest.rf_sq_stores.told","rf.stores.back_first"],road="lantern"),
       O("Your Warren, your rules. Share it your way.","front",set=["quest.rf_sq_stores.told","rf.stores.rules_kept"],road="iron")],
 ends={"back":[("Hobb","The back. Huh. They'll talk about it for a month."),(NA,"The woman at the back holds out her bowl. Her hands are shaking.")],
       "front":[("Hobb","Rules it is. At least there's more to go round now."),(NA,"The queue shuffles forward. The back of it doesn't move much.")]})

# ---- Long Ears for Sale (q_rf_sq_snares)
talk("qd_rf_sq_snares_open","q_rf_sq_snares","The mother at the frozen falls.",
 [("Warrenkin mother","He went to check our snares this morning. These aren't ours. Look at the wire. City wire."),
  ("Warrenkin mother","There are men who sell us down the mountain. Ears for the trophy market. Whole ones for worse."),
  ("Warrenkin mother","I can't go into their camp. They'd just have two of us.")],
 "At the frozen falls once the rabbit way is open","Warrenkin mother",need=GATE,
 opts=[O("I'll bring him back.","a",set=["quest.rf_sq_snares.met"])],ends={"a":[("Warrenkin mother","Follow the wire. It goes down the storm gap.")]})
fight("enc_rf_sq_snares","q_rf_sq_snares","the snare-men's camp in the storm gap",
 [(NA,"Cages stacked under a tarp. Price tags on string. The boy is in the bottom cage with his ears tied flat."),
  ("Snare-man","Look at that. Another one walked in on its own. Grab it.")],
 [(NA,"The camp is quiet. The boy watches you work the cage open as if he isn't sure which kind of human you are.")])
talk("qd_rf_sq_snares_turn","q_rf_sq_snares","Turn-in at the falls.",
 [(NA,"The boy runs the last stretch across the ice. His mother catches him and doesn't let go."),
  ("Warrenkin mother","You're human. I keep forgetting that. ...I'll try to keep forgetting it.")],
 "With the boy, after the fight","Warrenkin mother",need=["quest.rf_sq_snares.met","encounter.enc_rf_sq_snares.won|encounter.enc_rf_sq_snares.spared"],
 opts=[O("Keep him off the low snares.","a",set=["quest.rf_sq_snares.told"])],ends={"a":[("Warrenkin mother","We'll set our own wire further up. Thank you.")]})

# ---- The One Who Forgets (q_rf_sq_forgets)
talk("qd_rf_sq_forgets_open","q_rf_sq_forgets","Tamsin's granddaughter, Wren.",
 [("Wren","Grandfather's losing words. He lost 'mother' last winter. 'Snow' the winter before. He calls it the white now."),
  ("Wren","He remembers how the Warren was made. He's the last who heard it from someone who was there."),
  ("Wren","Nobody here wants to hear it. Will you? Before it goes?")],
 "At Tamsin's burrow once the rabbit way is open","Wren",need=GATE,
 opts=[O("I'll sit with him.","a",set=["quest.rf_sq_forgets.met"])],ends={"a":[("Wren","Be patient. When he stops, wait. Sometimes it comes back.")]})
talk("qd_rf_sq_forgets_tale","q_rf_sq_forgets","Tamsin tells how the Warren was made (sets quest.rf_sq_forgets.heard).",
 [("Tamsin","We were people. Farmers. Smiths. My grandmother's grandmother baked bread in the city."),
  ("Tamsin","Then the war came, the first one. The King had too few soldiers. He was... the word. Frightened. He was frightened."),
  ("Tamsin","He took the ones who couldn't say no. He made us quick. He made us hear the ground. He didn't ask what it would cost."),
  ("Tamsin","Some of us came out nearly the same. Some lost more. Faces. Words. ...The ones who lost less stand at the front now."),
  ("Tamsin","That's the shame of it. We learned it from him."),
  (NA,"He stops. His mouth moves round a word that isn't there. After a long time he pats your hand.")],
 "In Tamsin's burrow, after the open talk","Tamsin",need=["quest.rf_sq_forgets.met"],
 opts=[O("Wait with him.","a",set=["quest.rf_sq_forgets.heard"])],ends={"a":[("Tamsin","The white is coming. It's all right. Somebody heard.")]})
talk("qd_rf_sq_forgets_turn","q_rf_sq_forgets","Turn-in with Wren.",
 [("Wren","He told you? All of it? ...He never gets past the bread when he tells me."),
  ("Wren","Will you remember it? Somebody has to remember it right.")],
 "After the tale","Wren",need=["quest.rf_sq_forgets.heard"],
 opts=[O("Every word.","a",set=["quest.rf_sq_forgets.told"])],ends={"a":[("Wren","Then he can forget. It's safe now.")]})

# ---- Those Who Left (q_rf_sq_left)
talk("qd_rf_sq_left_open","q_rf_sq_left","A Warren gatekeeper, about the ones who went down.",
 [("Warren gatekeeper","Some of ours went down to the villages. Hoods up, ears flat, working for human pay."),
  ("Warren gatekeeper","Word came back a Cult crew took them. Penned at the burned mill on the Herds' Highway."),
  ("Warren gatekeeper","The Elders say they chose to leave. That the gate stays shut for them. ...I'm only the gatekeeper.")],
 "At the Warren gate once the rabbit way is open","Warren gatekeeper",need=GATE,
 opts=[O("I'll go to the mill.","a",set=["quest.rf_sq_left.met"])],ends={"a":[("Warren gatekeeper","If you bring them back, I'll be here. That's all I can promise.")]})
fight("enc_rf_sq_left","q_rf_sq_left","the burned mill on the Herds' Highway",
 [(NA,"The mill is a black shell. In the yard, pens of split rail, and hooded figures behind them who don't look up."),
  ("Cult overseer","More hands for the rite. Put that one in with the rest.")],
 [(NA,"The overseer is down. One by one the hoods come off. Long ears, scarred and folded flat from months of hiding them.")])
talk("qd_rf_sq_left_gate","q_rf_sq_left","At the Warren gate with the freed workers: does it open?",
 [(NA,"The gate is shut. Behind you, the ones from the mill wait with their hoods in their hands."),
  ("Warren gatekeeper","The Elders haven't changed their minds. They want to know why these get back in when they chose to go."),
  ("Freed Warrenkin","We went down so the stores would last. Every mark we earned came back up this mountain.")],
 "At the gate after the mill fight","Warren gatekeeper",need=["quest.rf_sq_left.met","encounter.enc_rf_sq_left.won|encounter.enc_rf_sq_left.spared"],
 opts=[O("They paid for the stores. Open the gate.","open",set=["quest.rf_sq_left.told","rf.left.let_in"],road="lantern"),
       O("Then they'll come to the city with me.","city",set=["quest.rf_sq_left.told","rf.left.to_city"],road="iron")],
 ends={"open":[(NA,"A long silence. Then the bar scrapes back. The gatekeeper doesn't look at the Elders' window as they go in.")],
       "city":[("Freed Warrenkin","The city. With our hoods down?"),(NA,"The gatekeeper watches them follow you down the path and says nothing at all.")]})

# ---- What the Hungry Do (q_rf_sq_hungry)
talk("qd_rf_sq_hungry_open","q_rf_sq_hungry","The drover on the highway.",
 [("Drover","Thieves. Hooded, quick as hares. They had my grain wagon off the road before I'd got my boots on."),
  ("Drover","Then the howling started out that way. I'm not going after it. You look like you might.")],
 "On the Herds' Highway once the rabbit way is open","Drover",need=GATE,
 opts=[O("I'll follow the grain.","a",set=["quest.rf_sq_hungry.met"])],ends={"a":[("Drover","Follow the spill. They weren't careful with the sacks.")]})
fight("enc_rf_sq_hungry","q_rf_sq_hungry","a gully off the highway",
 [(NA,"The grain trail ends in a gully. Young Warrenkin crouch on the stolen sacks, ears up. Above them the Pack Hunters spread out, giggling."),
  ("Young Warrenkin","Don't let them have us! Please! We'll give the grain back!")],
 [("Young Warrenkin","They're gone? ...You're not going to drag us back, are you? We were hungry. Everybody's hungry.")])
talk("qd_rf_sq_hungry_turn","q_rf_sq_hungry","Turn-in: what the player tells the drover.",
 [("Drover","Well? Did you find my wagon? My grain?")],
 "Back with the drover after the gully fight","Drover",need=["quest.rf_sq_hungry.met","encounter.enc_rf_sq_hungry.won|encounter.enc_rf_sq_hungry.spared"],
 opts=[O("Pack Hunters had it. There's nothing left.","lie",set=["quest.rf_sq_hungry.told","rf.hungry.lied"],road="lantern"),
       O("Warren children took it. They were starving.","truth",set=["quest.rf_sq_hungry.told","rf.hungry.truth"])],
 ends={"lie":[("Drover","Animals. Well. Can't hang a Pack Hunter. Thanks for looking.")],
       "truth":[("Drover","Rabbit brats. ...Starving, you said."),(NA,"He looks up at the mountain a long time."),("Drover","Next time they can ask.")]})

for e in ERR: print("LINT",e)
assert not ERR, len(ERR)
OUTD=os.path.join(HERE,"quest_talk")
write([OUTD,"/mnt/project-files/v9-plan/scripts/quest_talk"],"Rabbit Folk side quests in the Verge: when each file plays","PLAY_WHEN_rabbit.md")
idx={}
for fid,q in L: idx.setdefault(q,[]).append(fid)
json.dump({"draft":True,"about":"Rabbit Folk side quests (quests thread q_rf_sq_*) -> talk files. met and told steps as the quests thread set them; forgets also sets quest.rf_sq_forgets.heard. New choice flags: rf.stores.back_first|rules_kept, rf.left.let_in|to_city, rf.hungry.lied|truth.",
           "quests":idx},open(os.path.join(OUTD,"index_batch6_rabbit.json"),"w"),indent=1)
print("quests",len(idx),"files",len(L))
