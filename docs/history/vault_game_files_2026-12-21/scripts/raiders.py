# The raider cycle's talk (systems patch 0021, data/world/overworld.json; Oriid's map 17:36: the NE plains' farms are raided,
# burned and rebuilt until the player wipes the raider party; raiders are mostly corrupted Cultists, "bad people").
# Settlement and party names are systems' drafts. Priest-hunt clues: Ash Hounds -> the Shepherd, Grey Choir -> the Reader,
# Tallow Men -> the Chandler, the Last Tithe (Act 4) -> the Almoner. The Redcaps are human and carry no clue.
# The Cult offer is gated on heart.evil_run (the evil route). The dark-hero path (Iron road, "neither") never sees it [Oriid 17:36].
from lib import *
import lib

# ----- Settlement states -----
conv("rd_settle_thriving","A thriving NE settlement. Bark.","a",[N("a","Farmer","Good harvest. Don't say it too loud. Somebody out there's always listening for good news.")],
 "Endless Reach settlements","Passing a settlement in the thriving state","Farmer")
conv("rd_settle_raided","A settlement under raid. The player arrives mid-raid.","a",[N("a","Farmer","They're in the barns! Get the children to the well house, the well house!")],
 "Endless Reach settlements","Arriving during a raid","Farmer")
conv("rd_settle_burned","A burned settlement. A survivor in the ashes.","a",[
 N("a","Survivor","Third time. They come, they take, they burn, they go. We build it again. What else is there to do with a farm?",options=[
  O("Who did this?","b"),
  O("I'll find them.","c",set=["raid.vowed"])]),
 N("b","Survivor","Grey robes. Singing, some of them. They don't even want the grain. They want the people.",next="c0"),
 N("c0","Survivor","Are you going after them?",options=[O("I'll find them.","c",set=["raid.vowed"]),O("Not today.","d")]),
 N("c","Survivor","Their camp's in the gully past the old mill. You'll smell it before you see it."),
 N("d","Survivor","No. Nobody does.")],
 "Endless Reach settlements","Visiting a settlement in the burned state","Survivor")
conv("rd_settle_rebuilding","A rebuilding settlement. Bark.","a",[N("a","Carpenter","New roof by the solstice. If they leave us alone that long.")],
 "Endless Reach settlements","Passing a settlement in the rebuilding state","Carpenter")
conv("rd_settle_freed","A settlement whose raider party is gone for good. Plays once, the first visit after.","a",[
 N("a","Farmer","They say you're the one. The gully's quiet. We've never had a quiet gully.",next="b"),
 N("b","Farmer","Stay for supper. Don't argue, everybody here's already cooking.")],
 "Endless Reach settlements","First visit after its raider party is wiped out","Farmer")

# ----- Raider party leaders, before the fight -----
P=[("ash_hounds","Ash Hounds","Kennel-master Brisk","Good dogs. Good dogs. The Shepherd says even dogs can be saved. I think he's wrong about the dogs."),
 ("grey_choir","Grey Choir","Cantor Ilm","Sing with us. Everyone sings eventually. It's only the last line people argue about."),
 ("tallow_men","Tallow Men","Wick-boss Harl","We take what burns and leave the rest in the dark. The Chandler keeps the count. Everything's counted."),
 ("redcaps","Redcaps","Corran Red","Nothing holy about it, friend. Grain's grain. Your boots look about my size."),
 ("last_tithe","the Last Tithe","Tithe-sister Mabry","She fed them first. That was the kindness. Now we collect.")]
for pid,party,boss,line in P:
    conv(f"rd_{pid}_pre",f"Raider leader of the {party}, before the fight.","a",[N("a",boss,line)],
         "Endless Reach raider camps",f"Entering the {party} camp, before the leader fight","{boss}".format(boss=boss))
# ----- Priest-hunt clues, found on the Cult leaders -----
CL=[("ash_hounds","Kennel tally","A tally of Thralls handed on, signed with a crook where a name should be. Delivery: the shearing pens below the quarry road, every new moon."),
 ("grey_choir","Hymn sheet","A hymn with a line of Field Grammar written under the tune in a cramped, inky hand. In the margin: 'cisterns, the painted lens door'."),
 ("tallow_men","Ration slip","A slip ruling how much crystal power each Reach farm may draw this month, stamped by a substation under the Veinworks. Every number is a little lower than last month."),
 ("last_tithe","Bread-stamp","A bread-stamp with a sheaf, warm in the hand. A name list wrapped round it, every name crossed through but one.")]
for pid,title,text in CL:
    conv(f"rd_{pid}_clue",f"Priest-hunt clue on the {pid} leader: {title}.","a",[N("a","Narration",text)],
         "Endless Reach raider camps",f"Looting the {pid} leader; adds a hunt-board clue","none (narration card)")

# ----- The Cult offer (evil route only) -----
conv("rd_cult_offer","The evil route only: a Cult raider leader offers the player a place in the band. Gated on heart.evil_run; never on the dark-hero (Iron road, neither) path.","a",[
 N("a","Cantor Ilm","You've done things the farms whisper about. We've been listening. You'd sing well with us.",options=[
  O("Take the robe.","join",need=["heart.evil_run"],set=["raid.joined_cult"],heart="evil"),
  O("I don't sing for anyone.","no",set=["raid.refused_cult"])]),
 N("join","Cantor Ilm","Then the farms are yours too. Take what you like. Bring us the people."),
 N("no","Cantor Ilm","No. You hum, though. We'll wait. We're good at it.")],
 "Endless Reach raider camps","Approaching any Cult raider camp peacefully, on heart.evil_run only","Cantor Ilm")

lib.write(["raiders","/mnt/project-files/v9-plan/scripts/raiders"],"The raider cycle: when each conversation plays","PLAY_WHEN.md")
