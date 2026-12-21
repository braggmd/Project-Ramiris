# Romance scenes in full (2026-12-03, coordinator relay 21:00Z), at Oriid's level: fade to black with implications [Oriid Direct - 20:05 - 12/02/2026].
# Suggestive staging and lines, a plain yes or no asked out loud before anything happens, the cut before anything is shown, no nudity, adults only.
# Builds on the outlines already in play: rm_<id>_spark (companions/), rm_<id>_commit (romance/), the camp and gate echoes (echoes/ec_romance_<id>_*).
# Writes, per companion:
#   rm_<id>_night  the full night scene (replaces the five-line narration that companions.py used to write under the same id, so the build's refs hold)
#   rm_<id>_after  the next morning at camp: another companion notices
#   rm_<id>_moon   the last night before the ring tower, straight after ec_romance_<id>_gate
# Wade never speaks here: his lines are gesture cards. Writes scripts/romance_scenes/. DRAFT, every line a placeholder for Luna.
import os, sys, re
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import N, O, conv, write, no_three, BAD
HERE=os.path.dirname(os.path.abspath(__file__))
X=BAD+[re.compile(p,re.I) for p in [r"\bfavou?r\b",r"\bcolor\b",r"\bcombo\b",r"\bposture\b",r"\blamp-bearer\b",r"\b(temperance|chastity|diligence|kindness|charity|humility|patien(ce|t)|virtue)\b"]]
def lint(w,s):
    for b in X: assert not b.search(s),(w,s)
    no_three(w,s)
NA="Narration"
NAME={"saiya":"Saiya","rhen":"Rhen Windmane","kaelin":"Kaelin Windreed","lirael":"Lirael Mossvein","wade":"Wade Merrick"}
def scene(id,comment,sc,when,need,speaker,spec):
    # spec: list of (node id, who, line, next) where next is a node id, None, or a list of (option text, goto, set)
    nodes=[]
    for nid,who,line,nx in spec:
        lint(id,line)
        if isinstance(nx,list):
            for t,_,_ in nx: lint(id,t)
            nodes.append(N(nid,who,line,options=[O(t,g,set=s) for t,g,s in nx]))
        else: nodes.append(N(nid,who,line,next=nx))
    conv(id,comment,spec[0][0],nodes,sc,when,speaker,need=need)

def night(cid,s):
    who=NAME[cid]; sp=who if cid!="wade" else "Wade Merrick (gesture card)"
    scene(f"rm_{cid}_night",f"Romance, the night with {who} after the commit, in Act 4 before the Seal Break. Fade to black with implications "
          f"[Oriid Direct - 20:05 - 12/02/2026]: the question is asked out loud and answered, the cut is the 'fade' node, the morning follows. "
          f"'Not tonight' leaves romance.{cid}.night unset, so it plays again at a later rest. Full scene, 2026-12-03.",
          "Romance track",f"Act 4, at rest with {who}, with romance.{cid} and without romance.{cid}.night; cut to black on the 'fade' node and hold black for 2 s before 'morning'",
          [f"romance.{cid}",f"!romance.{cid}.night"],sp,s)
def after(cid,obs,lines):
    who=NAME[cid]; spec=[(f"n{i}",w,l,(f"n{i+1}" if i+1<len(lines) else None)) for i,(w,l) in enumerate(lines)]
    scene(f"rm_{cid}_after",f"Romance, the morning after the night with {who}: {NAME[obs]} notices and says as much as is polite, and a little more.","Romance track",
          f"The first camp morning after romance.{cid}.night is set, if {NAME[obs]} is in the party",
          [f"romance.{cid}.night","companion.wade.loyal" if obs=="wade" else f"comp.{obs}.state=party"],lines[0][0],spec)
def moon(cid,s):
    who=NAME[cid]; sp=who if cid!="wade" else "Wade Merrick (gesture card)"
    scene(f"rm_{cid}_moon",f"Romance, the last night before the ring tower with {who}. Plays straight after ec_romance_{cid}_gate. Fade to black on the last node.",
          "sc_5_00 (the island castle)",f"Night at the island castle before the ring tower climb, straight after ec_romance_{cid}_gate, if romance.{cid} and romance.{cid}.night",
          [f"romance.{cid}",f"romance.{cid}.night"],sp,s)
Y=lambda c:[f"romance.{c}.night"]

# ---------------- Saiya ----------------
S="Saiya"
night("saiya",[
 ("set",NA,"The night before the hunt. She's on the roof with her boots off and her knees drawn up, and for once she isn't selling anything.","talk"),
 ("talk",S,"Look at me. No stock, no pitch. I keep reaching for a price and there isn't one.","made"),
 ("made",S,"I was made in a room with no windows. Did I ever tell you that? Everything I've had since, I picked.",[("And tonight?","a1",None),("You picked me.","a2",None),("We don't have to do anything tonight.","later",None)]),
 ("a1",S,"Tonight I'm picking again. Slowly. I want to remember the order I did it in.","hand"),
 ("a2",S,"Don't sound so pleased with yourself. Fine. Sound a bit pleased.","hand"),
 ("hand",NA,"She stands and holds out her hand. Her fingers are cold from the slates.","ask"),
 ("ask",S,"Come inside with me. Say yes or say no, out loud. I've had enough things decided for me.",[("Yes.","yes",Y("saiya")),("Not tonight.","later",None)]),
 ("yes",NA,"She takes you down through the hatch. The shutter comes down behind you, and on the street below the last lamp goes out.","fade"),
 ("fade",NA,"Somewhere a dog barks twice and gives up. The shutter stays down until morning.","morning"),
 ("morning",NA,"Morning. She's up first, sitting cross-legged on the bed in your shirt, with the ledger open on her knee.","log"),
 ("log",S,"I'm logging it. Don't look. Your side of the ledger is blank, and I've decided I don't mind owing this one.",[("What did you write on your side?","m1",None),("Come back to bed.","m2",None)]),
 ("m1",S,"One word. You can read it when we're old.",None),
 ("m2",S,"The hunt waits for nobody. It can wait an hour.","m2b"),
 ("m2b",NA,"It waits an hour.",None),
 ("later",S,"Good. I mean that. Ask me again when the fire's this low. I'll still be here, which is a new thing for me.",None)])
after("saiya","rhen",[("Rhen Windmane","Saiya's humming. I've ridden with her a long while and she's never once hummed."),
 ("Rhen Windmane","I've saddled your horse for you this morning. Clan custom. Don't ask me what it means. You know what it means.")])
moon("saiya",[
 ("set",NA,"The island castle, the night before the tower. She's found the one room with a door that locks.","talk"),
 ("talk",S,"I checked the hinges. I checked the window. I've run out of things to check.",[("Then stop checking.","a",None),("Sit with me.","b",None)]),
 ("a",NA,"She laughs, low in her throat, and turns the key.","end"),
 ("b",S,"Sit with you. Yes. Then the key. In that order.","end"),
 ("end",NA,"The candle gutters. Neither of you gets up to trim it.",None)])

# ---------------- Rhen ----------------
R="Rhen Windmane"
night("rhen",[
 ("set",NA,"He takes you up to the Sky Sentinel Grove after dark and names the stars the Clans steer by. About half of them he's making up.","talk"),
 ("talk",R,"That one's the Lame Mare. That one beside it is the Second Lame Mare. We had a lot of lame mares.",[("You're making these up.","a1",None),("Name one for me.","a2",None),("Let's ride back. It's late.","later",None)]),
 ("a1",R,"Every one. My father did the same to me. I knew, and I let him, and that was the whole point of it.","hand"),
 ("a2",R,"I haven't earned the right one yet. Give me till morning.","hand"),
 ("hand",NA,"He stops talking. His hand finds the back of your neck, warm through the cold, and stays there.","ask"),
 ("ask",R,"I'll ask you plainly, because the Clans do. Do you want to stay up here with me tonight?",[("Yes.","yes",Y("rhen")),("Not tonight.","later",None)]),
 ("yes",NA,"He spreads his riding cloak on the grass. Down the slope the horses turn their heads away together, the way they do when they've been told to.","fade"),
 ("fade",NA,"The wind comes up over the Grove and takes the rest.","morning"),
 ("morning",NA,"Dawn. He's sitting up with the cloak round both of you, and he looks like a man who didn't sleep and doesn't mind.","star"),
 ("star",R,"I made up one more. Low in the east, the bright one. It's you. It's the worst name I've ever given a star.",[("What's it called?","m1",None),("Keep it to yourself.","m2",None)]),
 ("m1",R,"The Mare That Stayed. I told you it was bad.",None),
 ("m2",R,"Good. A Clan man should have one secret. Mine's up there now, where everyone can see it.",None),
 ("later",R,"Then we ride back. I'll ask again somewhere with a better view. There's always a better view.",None)])
after("rhen","kaelin",[("Kaelin Windreed","Rhen's renamed a star. He's telling everyone. He's told the horses twice."),
 ("Kaelin Windreed","I've heard a great many memories of mornings like this one. They all sound the way his voice sounds today.")])
moon("rhen",[
 ("set",NA,"Rhen has walked the horses down to the shore for the last time. They can't climb where you're going.","talk"),
 ("talk",R,"If I don't come down, tell the Clans I named a star and got the name wrong.",[("You're coming down.","a",None),("Tell them yourself.","b",None)]),
 ("a",R,"Then give me a reason to be sure of it.","end"),
 ("b",R,"Fine. I'll tell them myself. Come here first.","end"),
 ("end",NA,"On the shore below, the horses settle for the night. Up here, the door closes.",None)])

# ---------------- Kaelin ----------------
K="Kaelin Windreed"
night("kaelin",[
 ("set",NA,"Her tent, late. The Shards on her belt are murmuring the way they always do, other people's memories leaking out like heat.","talk"),
 ("talk",K,"They never stop. Every one of them is somebody's best night or somebody's worst. I've lived through hundreds of both.",[("What about yours?","a1",None),("Take them off.","a2",None),("Get some sleep. I'll sit outside.","later",None)]),
 ("a1",K,"I've never had a best one of my own. I've only ever borrowed them.","hand"),
 ("a2",K,"Bold. All right.","a2b"),
 ("a2b",NA,"She unhooks them one at a time and lays each Shard face down. The tent goes quieter with every one.","hand"),
 ("hand",NA,"When the last one is down she takes your hand and lays it flat over her heart. It's going fast.","ask"),
 ("ask",K,"That's mine. That isn't a recording. I want tonight to be the first memory nobody else can hear. If you want that too, say so.",[("Yes.","yes",Y("kaelin")),("Not tonight.","later",None)]),
 ("yes",NA,"She pulls the tent flap closed. For once, nothing in the dark is talking.","fade"),
 ("fade",NA,"Outside, the fire burns down and nobody gets up to feed it.","morning"),
 ("morning",NA,"Morning. Every Shard on her belt is out of order, and she's looking at them as if they're someone else's mess.","order"),
 ("order",K,"I always put them back in order. Every night, since I was small.",[("Want help?","m1",None),("Leave them.","m2",None)]),
 ("m1",K,"No. Some things should stay where they were dropped.",None),
 ("m2",K,"I was going to. I wanted to hear you say it.",None),
 ("later",K,"All right. Sit close enough that I can hear you breathing. That's a memory too.",None)])
after("kaelin","lirael",[("Lirael Mossvein","Kaelin's Shards are in a heap and she's left them there. In a forest, that would mean a storm had been through."),
 ("Lirael Mossvein","I'll make tea. Strong tea. For both of you, I think.")])
moon("kaelin",[
 ("set",NA,"She's taken every Shard off her belt and shut them in a box, and she's sitting on the lid.","talk"),
 ("talk",K,"Whatever's up there, I want to walk in carrying one memory. Mine.",[("Then let's make it a good one.","a",None),("You already have it.","b",None)]),
 ("a",K,"Bold again. I like it when you're bold.","end"),
 ("b",K,"I have one. I'd like another. Greedy, I know.","end"),
 ("end",NA,"She blows out the lamp. In the box, the Shards stay silent.",None)])

# ---------------- Lirael ----------------
L="Lirael Mossvein"
night("lirael",[
 ("set",NA,"The canopy room, at the top of the oldest tree. She shows you the rings in a cut branch, one for every year, and sets your fingers on the outermost.","talk"),
 ("talk",L,"This one's ours. It isn't finished. Trees don't hurry, and I've decided I won't either.",[("How long does a ring take?","a1",None),("You've been thinking about this.","a2",None),("Let's go down. It's cold up here.","later",None)]),
 ("a1",L,"A year. Or one night, if you're counting the way I am.","hand"),
 ("a2",L,"Since the first time you stood still long enough for me to look at you properly.","hand"),
 ("hand",NA,"The leaves above close like a hand and the room goes green and dim. She unpins her hair, and the moss on the walls glows a little brighter, as if it were listening.","ask"),
 ("ask",L,"I'm asking once, the way you'd ask a tree before you cut. Do you want to stay?",[("Yes.","yes",Y("lirael")),("Not tonight.","later",None)]),
 ("yes",NA,"She reaches past you and draws the hanging vines shut across the doorway. Far below, the river keeps on talking to itself.","fade"),
 ("fade",NA,"The moss glows for a long while, and then it doesn't.","morning"),
 ("morning",NA,"First light. There's a pressed leaf by your boot with two small dents in it, where fingers held it hard.","leaf"),
 ("leaf",L,"I don't remember leaving that.",[("Liar.","m1",None),("Keep it.","m2",None)]),
 ("m1",L,"Fine. I remember. I remember all of it. Give it here, it's going in the book.",None),
 ("m2",L,"No, you keep it. Put it somewhere warm. It's the first leaf of the ring.",None),
 ("later",L,"Then down we go. I'll ask again in a season. I'm good at seasons.",None)])
after("lirael","saiya",[("Saiya","There's moss on your collar. Fresh moss. The canopy room kind."),
 ("Saiya","Don't. I sell information for a living, and this one I'm keeping for free.")])
moon("lirael",[
 ("set",NA,"There is one tree on the island, bent crooked by the wind off the sea. She's found it, of course.","talk"),
 ("talk",L,"It's been growing here alone since before the castle stood. I thought it deserved some company.",[("Stay with it tonight.","a",None),("Stay with me tonight.","b",None)]),
 ("a",L,"That's the same thing, if you sit where I'm sitting.","end"),
 ("b",L,"I was hoping you'd put it that way.","end"),
 ("end",NA,"The wind drops off the sea. Under the crooked tree, nobody is cold for long.",None)])

# ---------------- Wade (gesture cards, he never speaks) ----------------
night("wade",[
 ("set",NA,"The last camp before the Seal. He's been sharpening the same sword for an hour, and the edge stopped needing it long ago.","strip"),
 ("strip",NA,"He sets it down and starts on the armour instead: the gauntlets first, then each strap undone slowly, like a man counting.",[("Help him with the buckles.","a1",None),("Sit and wait.","a2",None),("Leave him to it and turn in.","later",None)]),
 ("a1",NA,"Your fingers find the buckles at his back. He goes very still under your hands, and then he lets you.","ask"),
 ("a2",NA,"You wait. He takes his time. Every piece goes down on the stone carefully, as if it might wake someone.","ask"),
 ("ask",NA,"Under the plate every scar is old. He looks at you and lifts his brows: the question, asked plainly. When you don't answer at once, he asks again the same way.",[("Nod.","yes",Y("wade")),("Shake your head, gently.","later",None)]),
 ("yes",NA,"The second time he's smiling, which you've seen perhaps three times. He reaches out and puts the fire out with a handful of earth.","fade"),
 ("fade",NA,"The dark is very quiet for a while.","morning"),
 ("morning",NA,"In the morning the armour is where he left it, in a neat pile. He's beside it, asleep. You've never once seen him sleep.",[("Let him sleep.","m1",None),("Wake him.","m2",None)]),
 ("m1",NA,"You let him. When he wakes he finds your hand without opening his eyes, as if he'd always known where it would be.",None),
 ("m2",NA,"You touch his shoulder. He's awake at once with his hand going for a sword that isn't there. Then he sees it's you, and the hand changes its mind.",None),
 ("later",NA,"He nods. He puts one piece of armour back on. Only one. He sits beside you with the rest still on the stone. The offer stays open.",None)])
after("wade","saiya",[("Saiya","Wade slept. Our Wade, who I've watched sit up every night with a sword across his knees."),
 ("Saiya","Whatever you said to him, keep saying it.")])
moon("wade",[
 ("set",NA,"He's taken his armour off without being asked. It's already on the stone in its neat pile.","hand"),
 ("hand",NA,"He holds out his bare hand, palm up, the way he did the first time.",[("Take it.","a",None),("Take it, and hold on.","b",None)]),
 ("a",NA,"His fingers close over yours, carefully.","end"),
 ("b",NA,"He holds on too, hard enough that you can feel how afraid he is of tomorrow. He will never tell you so.","end"),
 ("end",NA,"The fire burns out. This time neither of you puts it out.",None)])
write(["/mnt/project-files/v9-plan/scripts/romance_scenes",os.path.join(HERE,"romance_scenes")],"Romance scenes in full: when each plays","PLAY_WHEN.md")
