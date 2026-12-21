from lib import *
B={"saiya":("Saiya",[("road","Business, or company? I sell both, at different prices.","Meeting Saiya again on the road"),
  ("cult_lamp","That smoke is wrong. Don't breathe it.","Near a Cult censer with Saiya in the party"),
  ("lantern","Kind. It will cost you. Do it anyway.","After a Lantern-road choice she saw"),
  ("iron","Fast. They'll pay for it. You know that.","After an Iron-road choice she saw"),
  ("evil","I've seen people start like this.","After an evil-tagged choice she saw"),
  ("good","Thank you.","After a good-tagged choice she saw"),
  ("hurt","Sit down before you fall down.","Player at low health"),
  ("monastery","My people are frightened. I can't stay long.","At each monastery warning stage")]),
 "rhen":("Rhen Windmane",[("road","Good wind. Ride faster.","Open road"),("storm","Two hours. Maybe one.","A storm coming"),
  ("edge","That's the White Wall. Don't.","The edge storm in sight"),("echo","That's her. The first of my line. She rode for him.","Stormheart Echo room"),
  ("lantern","Slow, but your way gets everyone home.","After a Lantern-road choice he saw"),("iron","Ha. The Clans would like you.","After an Iron-road choice he saw"),
  ("evil","The Reach remembers that kind of thing.","After an evil-tagged choice he saw"),("good","Now that's a story I'll tell.","After a good-tagged choice he saw"),
  ("laugh","I hate that sound. Kill the loud one first.","Pack Hunters laughing nearby")]),
 "kaelin":("Kaelin Windreed",[("shard","Do you hear it? No. Of course not.","A Whisper Shard nearby"),("inkward","So many voices, and none of them true.","Entering Inkward"),
  ("ironroot","They're telling the Sixth King's story. Listen.","Ironroot Cathedral"),("tomb","He didn't stop because he failed. He was waiting for something.","The tomb"),
  ("lantern","That was the whole truth. Thank you.","After a Lantern-road choice she saw"),("iron","Shorter isn't always kinder.","After an Iron-road choice she saw"),
  ("evil","I don't want to remember that.","After an evil-tagged choice she saw"),("good","I'll keep that one.","After a good-tagged choice she saw"),
  ("hurt","Your heartbeat's wrong. Rest.","Player at low health")]),
 "lirael":("Lirael Mossvein",[("burned","Someone wasted that.","A burned field"),("city","Not one tree. How do you breathe?","A city street"),
  ("wound","It's spreading. Faster than last time.","Near the Veil's Wound"),("aqua","Heal it. Don't argue, heal it.","Azure Shallows"),
  ("lantern","Good. Growing takes time.","After a Lantern-road choice she saw"),("iron","Fire is quick. So is regret.","After an Iron-road choice she saw"),
  ("evil","I'll remember you did that.","After an evil-tagged choice she saw"),("good","Keep one green thing alive for me. You just did.","After a good-tagged choice she saw"),
  ("stone","Stone. Like the trees at the edge.","Calcified bodies on the road")])}
for key,(name,rows) in B.items():
    for ctx,line,when in rows:
        conv(f"bk_{key}_{ctx}",f"Bark, {name}. One line.","b",[N("b",name,line)],"Companion barks",when+"; once per area visit",name)
W=[("symbol","Wade stops and scrapes the Cult symbol off the wall with his gauntlet.","A Cult symbol on a wall"),
 ("katrina","At Katrina's name his head turns, once.","Katrina's name spoken nearby"),
 ("wound","Wade kneels and holds the wound closed, two beats longer than he needs to.","A companion wounded"),
 ("lantern","Wade gives a short nod.","After a Lantern-road choice he saw"),
 ("evil","Wade steps back half a pace and stays there.","After an evil-tagged choice he saw"),
 ("spare","Wade takes off his helm.","The player spares a cultist"),
 ("names","Wade reads every name on the stair. He doesn't carve his own.","At the names stair")]
for ctx,line,when in W:
    conv(f"bk_wade_{ctx}","Wade gesture card. He does not speak.","b",[N("b","Wade Merrick",line)],"Companion barks",when+" (Good branch, Act 4 on)","Wade Merrick (gesture card)")
PAIRS={"rhen_kaelin":[("Rhen Windmane","You never look at the sky."),("Kaelin Windreed","The sky never says anything.")],
 "rhen_kaelin_2":[("Kaelin Windreed","There's a rider in this shard. A woman. She laughs like you."),("Rhen Windmane","Stop it. ...No. Go on.")],
 "rhen_kaelin_3":[("Rhen Windmane","The riders past the storm are alive. Somewhere."),("Kaelin Windreed","Then why don't the shards ever hear them?")],
 "rhen_lirael":[("Lirael Mossvein","Your horses trampled my seedlings."),("Rhen Windmane","Your seedlings were in my road.")],
 "rhen_lirael_2":[("Rhen Windmane","Your trees kept my horses dry. I owe you."),("Lirael Mossvein","You've a thing or two to give back to the trees.")],
 "rhen_lirael_3":[("Rhen Windmane","The Veil can graze our horses. Free."),("Lirael Mossvein","No. ...Let me think about it.")],
 "kaelin_lirael":[("Lirael Mossvein","What do trees remember?"),("Kaelin Windreed","Rain, mostly. And who touched them.")],
 "kaelin_lirael_2":[("Lirael Mossvein","Some memories should be burned."),("Kaelin Windreed","Then nobody learns from them.")],
 "kaelin_lirael_3":[("Kaelin Windreed","Here. The first tree in the Veil. Listen."),("Lirael Mossvein","She listens for a long time, with her hand on the shard.")],
 "rhen_wade":[("Rhen Windmane","Knock knock."),("Wade Merrick","Wade looks at him.")],
 "rhen_wade_2":[("Rhen Windmane","A Clan joke. A horse, a rider and a Guard walk into a tavern."),("Wade Merrick","Wade looks at him longer.")],
 "rhen_wade_3":[("Rhen Windmane","...and the horse pays."),("Wade Merrick","The corner of Wade's mouth moves. Almost.")],
 "wade_saiya":[("Saiya","They made both of us, in a way. I'll talk for both of us. You can listen."),("Wade Merrick","Wade listens to all of it.")]}
for pid,lines in PAIRS.items():
    nodes=[]
    for i,(who,l) in enumerate(lines):
        nodes.append(N(f"l{i+1}",who,l,next=(f"l{i+2}" if i+1<len(lines) else None)))
    n=pid.split("_")[-1]; base=pid if not n.isdigit() else pid.rsplit("_",1)[0]
    idx= n if n.isdigit() else "1"
    conv(f"bt_{base}_{idx}","Pair banter while walking. Exchanges unlock in order.","l1",nodes,"Pair banter",f"Both in party, walking 20 seconds with no fight; exchange {idx} of {base}","see nodes")
CAMP={"saiya":[("What will you never sell?","My name. The real one. Nobody's offered enough."),("Tell me about the lab.","Black tanks. A man who hummed. I was the one that worked."),("What did you give up?","Two of the seven. Dawn Light and Volt. I bought my way out with them."),("Why the pin?","The missionaries gave it to me. The first gift I ever had. I turn it when I lie. You knew that. I let you.")],
 "rhen":[("The last of your line?","My father had nine brothers. I have the sky."),("The herd rights.","Grass is the only thing we own. Owning it is the only thing we argue about."),("The riders past the storm.","My great-great-grandmother waved them off. She waited forty years."),("What would you build?","A road the Clans could ride all the way into the Ring, and be cheered.")],
 "kaelin":[("What does a memory sound like?","Like a bell rung in another room."),("The First King.","If he lied, I want the whole lie. I'm afraid it's worse than a lie."),("The Matron.","She raised me. She never once asked what I heard."),("The one you never play.","My mother's last day. Not yet. Ask me again.")],
 "lirael":[("The Verdant Heart.","It beats once a season. You'll feel it if you're still."),("What was Focusing meant to be?","Growing. Somebody took it and made it burning."),("Your sick.","Nine in the healing houses. Four I can't help."),("A grove of our own?","Somewhere nobody's ever burned. I'd like to plant it with you.")]}
for key,rows in CAMP.items():
    name=B[key][0]
    for i,(q,a) in enumerate(rows):
        conv(f"ct_{key}_{i+1}",f"Camp talk {i+1} with {name}. Unlocked by bond; talk 4 is the late romance hook, after the Oath.","ask",[
         N("ask",name,"The fire's low.",options=[O(q,"a",set=[f"ct.{key}.{i+1}"]),O("Just sit.","sit")]),
         N("a",name,a),N("sit","Narration","You sit together until the fire's out.")],
         "Camp talks",f"At rest with {name}, bond tier {i+1}"+(" and companion."+key+".oath" if i==3 else ""),name)
write(["/mnt/project-files/v9-plan/scripts/companion_banter","/home/user/oriid-s-obsidian-library/Claude/scripts/companion_banter"],"Companion banter: when each conversation plays","PLAY_WHEN.md")
