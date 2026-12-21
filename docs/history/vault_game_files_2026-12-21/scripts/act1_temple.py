# Act 1's opening at the temple, after the time skip (2026-12-03, coordinator relay 20:10Z; Oriid's resume card: "Act 1 opens at the temple
# after a time skip", canon A9, the First King's temple on the mountain side NW of the city centre). The Awakening itself stays a1_awaken
# (act1.py) and cs_1_awakening. This file writes the scenes around it: the morning, the road up, the queue at the Stone, the walk home.
# Minor call: Stone Day, a yearly morning when everyone who came of age that year lays a hand on the Awakening Stone. Most feel nothing.
# Writes scripts/act1_temple/ (talk). DRAFT.
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import N, O, conv, write
HERE=os.path.dirname(os.path.abspath(__file__))

conv("at1_opening","Act 1 opens. Title card after the time skip (cs_1_time_skip), then the household's morning.","a",[
 N("a","Narration","Act One.",next="b"),
 N("b","Narration","Years after the Festival, the lamps are lit again, and the city has learned to sleep through the bells.",next="c"),
 N("c","Narration","Two moons over the roofs. The small one is faintly gold, and nobody looks at it for long.",next="d"),
 N("d","Narration","Today is Stone Day. Everyone who came of age this year walks up to the temple and lays a hand on the Stone.",next="e"),
 N("e","Narration","Most of them feel nothing, and walk home hungry.")],
 "sc_1_06","First thing in Act 1, straight after cs_1_time_skip","Narration")

HOME={"brin":("Brin Calder","Boots on. Stone Day waits for nobody, and the Guard counts who turns up.","If the Stone does nothing, good. You've a place on the roll either way."),
 "pell":("Esen Pell","Stone Day. I've written you in for the morning. Don't make me cross it out.","Whatever happens up there, write it down after. Exactly. Then bring it to me."),
 "rook":("Rook Vane","Up. Stone Day. Wear the plain coat. Nobody remembers a plain coat.","If it lights for you, don't grin. Grins get remembered too."),
 "tovik":("Tovik Reed","The temple road's best walked early, before the crowd. Go on.","Put your hand down flat, like on a horse's neck. It'll know you mean it.")}
for key,(name,a,b) in HOME.items():
    conv(f"at1_morning_{key}",f"Act 1's first morning with {name}. Sends the player to the temple for Stone Day.","a",[
     N("a",name,a,options=[O("I'm going.","b",set=["act1.temple.called"]),O("What if nothing happens?","b",set=["act1.temple.called"])]),
     N("b",name,b)],
     "sc_1_06",f"The household's morning, after at1_opening, if household.{key}",name,need=[f"household.{key}"])

def bark(id,c,who,lines,when,need=None):
    conv(id,c,"n0",[N(f"n{i}",who,l,next=(f"n{i+1}" if i+1<len(lines) else None)) for i,l in enumerate(lines)],"sc_1_06",when,who,need=need)
bark("at1_road_pilgrim","The temple road: an old pilgrim coming down.","Old pilgrim",
 ["Stone Day? I did mine fifty years ago. Nothing at all.","Had a lovely breakfast after. That's the part I remember."],"On the temple road after act1.temple.called, once",need=["act1.temple.called"])
bark("at1_road_view","The temple road: the first turn where the Citadel shows on its hill to the west.","Narration",
 ["From the turn of the road you can see the whole city. West, on its raised hill, the Citadel. Its front half was never built.","Somewhere down there is the plaza. From up here it looks small enough to step over."],"The first switchback on the temple road, once",need=["act1.temple.called"])
bark("at1_road_vendor","The temple road: a vendor selling charms.","Charm seller",
 ["Luck charms for the Stone! Two for one. One for the hand, one for the nerves.","No? Smart. They don't work. They're very pretty, though."],"Near the temple gate on Stone Day",need=["act1.temple.called"])

conv("at1_queue","The queue at the Stone. Other youths wait. One of them is scared. Heart-neutral; no meter moves.","a",[
 N("a","Narration","A queue of youths winds round the temple porch. Somebody up front puts a hand on the Stone. Nothing. They walk off shrugging.",next="b"),
 N("b","Nervous youth","My cousin went last year. She said it was cold, that's all. Just cold.",options=[
  O("Then it's only cold.","calm"),
  O("Want to go before me?","swap"),
  O("Say nothing.","quiet")]),
 N("calm","Nervous youth","Only cold. Right. I can do cold.",next="turn"),
 N("swap","Nervous youth","No. No, if I don't go now I'll run home.",next="turn"),
 N("quiet","Narration","They nod to themselves anyway, as if you'd said something kind.",next="turn"),
 N("turn","Temple keeper","Next.")],
 "sc_1_06","At the temple porch, after act1.temple.called; leads into a1_awaken","Nervous youth",need=["act1.temple.called"])

conv("at1_after","Leaving the temple after a1_awaken. The queue saw something; nobody says what.","a",[
 N("a","Narration","The queue has gone very quiet. The nervous youth is staring at your hand.",next="b"),
 N("b","Nervous youth","Did it... was it cold?",options=[
  O("It was warm.","warm",need=["record.awakening.told"]),
  O("It was cold.","cold")]),
 N("warm","Nervous youth","Warm. Right. ...I'm going to go home now.",next="c"),
 N("cold","Narration","They don't believe you either. You can see it.",next="c"),
 N("c","Narration","The road home is the same road. It feels shorter. West, in the Crowns, a ridge you never noticed has an observatory on it.")],
 "sc_1_06","Right after a1_awaken, on the temple steps","Nervous youth",need=["aging.adult"])

BACK={"brin":("Brin Calder","You've got the look of someone who's been told something. Report, recruit.","Then you'll need a sword that isn't a stick. Muster Stair, first light."),
 "pell":("Esen Pell","You're early. Nothing happened, or everything did. Which?","I'll write it down. Then I'll write it down again, more carefully."),
 "rook":("Rook Vane","You grinned. I told you not to grin.","Fine. West, then. I know a man who sells maps that are mostly right."),
 "tovik":("Tovik Reed","It knew you. I can tell.","The Crowns are two days on foot. I'll pack you something that won't spoil.")}
for key,(name,a,b) in BACK.items():
    conv(f"at1_home_{key}",f"Back home after the Awakening with {name}. Points the player west to the Crowns (Pyre).","a",[
     N("a",name,a,next="b"),N("b",name,b)],
     "sc_1_06",f"Back at the household after a1_awaken, if household.{key}",name,need=[f"household.{key}","aging.adult"])

write(["/mnt/project-files/v9-plan/scripts/act1_temple",os.path.join(HERE,"act1_temple")],"Act 1 opens at the temple: when each conversation plays","PLAY_WHEN.md")
