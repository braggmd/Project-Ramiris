from lib import *
K=[("pyre","The Fourth King","the Store Below",
  ["A cellar under the sealed store, full of every lamp he lit as King.","An old man of light stands at the last lamp. If it's lit, the whole cellar lights.","He lights it. The roof comes down. He walks out of the rubble, and doesn't look back."],
  "Light only the last lamp. The cellar is begging for more.","The cellar stays dark around one small flame. The roof holds."),
 ("hoarfrost","The Third King","the Bridal Hall",
  ["A bridge across a chasm that holds only while two cross it in step.","An old man of light stands at the edge, alone. He has been standing there for years."],
  "Cross in step with someone. A companion, or the guide, if you freed her.","The bridge holds all the way across. Behind you, the old man takes one step onto it, and fades."),
 ("volt","The Fifth King","the Unfinished Line",
  ["The circuit that feeds the seal's weakest point.","An old King tests the last switch a third time. It fails. He leaves it."],
  "Finish the whole line in one go, with no rest.","The last switch closes. Far away, something in the sky goes a little quieter."),
 ("aqua","The Second King","the Warren Pool",
  ["A small hurt figure with long ears stands at the last door.","An old King of light walks past her, and out."],
  "Heal everything here, including the thing attacking you.","The child of light gets up, and walks out ahead of you."),
 ("thrum","The Sixth King","the Twelfth Door",
  ["A door that asks for the crown.","An old man of light stands in front of it, very still. He is still standing there because he is still alive."],
  "Give something real at the door: one power tier, until the trial ends.","The door opens. The old man doesn't move. Maybe one day."),
 ("draw","The First King","the Bottom of the Well",
  ["Total dark. A long way down.","A tall man of light walks down alone and will not let anyone carry him. He never reaches the bottom."],
  "Let a Listener carry you the last stretch.","You reach the bottom. Someone set you down gently."),
 ("dawnlight","The First King","the tomb",
  ["The Waste at night. The slow sun has gone down and will not rise.","An old man of light sits by the tomb door and its seven empty sockets. He was the first to fail the last step."],
  "Carry light to all seven sockets. Out here, it has to be your own.","Seven lights in the door. The old man looks at them for a long time, then lies down to sleep.")]
# Luna PQ/EP review: keep "The light settles." as the shared ritual and give each Echo its own two closers.
KTC={"pyre":("The old face turns toward you, and for once it isn't looking at a lamp.","Behind you, the one small flame burns on."),
 "hoarfrost":("He turns, and for a step it looks as if he means to follow.","Behind you, the bridge creaks once under no weight at all."),
 "volt":("The old King looks at the closed switch, then at you. He nods once.","Behind you, the line hums on without him."),
 "aqua":("The old face turns toward the child of light, and stays there.","Behind you, the water goes still."),
 "thrum":("For a moment the old face turns toward you. The door stays open.","Behind you, the door does not close."),
 "draw":("Far above, the old face looks down the well at you.","Behind you, the dark is only dark again."),
 "dawnlight":("He opens his eyes once, and closes them.","Behind you, the seven lights hold.")}
for el,king,room,scene,goal,passed in K:
    nodes=[N(f"s{i+1}","Narration",l,next=f"s{i+2}") for i,l in enumerate(scene)]
    nodes.append(N(f"s{len(scene)+1}","First King",goal))
    conv(f"kt_{el}_enter",f"King's Trial, {el}: {room}, {king}'s final step. Second pass, layer 1.","s1",nodes,f"King's Trial ({el})","Entering the King's Trial door after key.late (Dawnlight: the tomb, Act 5)","Narration, then First King (voice)")
    conv(f"kt_{el}_passed",f"King's Trial, {el}, passed. Sets labyrinth.{el}.trial in code. A short word to the old Echo, no Heart tag.","p",[
     N("p","Narration",passed,options=[
      O("Say nothing.","quiet",set=[f"labyrinth.{el}.trial"]),
      O("You got close.","close",set=[f"labyrinth.{el}.trial",f"labyrinth.{el}.trial_spoke"],road="lantern"),
      O("Walk past him.","past",set=[f"labyrinth.{el}.trial"],road="iron")]),
     N("quiet","Narration","The light settles."),
     N("close","Narration",KTC[el][0]),
     N("past","Narration",KTC[el][1])],f"King's Trial ({el})","When the King's Trial is passed","Narration")
# Pacing fix P4 (2026-12-03): every second-pass visit has one changed room, so a revisit reads as a return and not a replay. One narration card on entry; the room change itself is in encounters/pacing_encounters_v1.json.
CH={"pyre":"Every lamp in the cellars is out. The only light is what you carry, and it throws a longer shadow than it used to.",
    "hoarfrost":"The ice has grown since you were last here. The bridge hall is narrower, and the chasm is a hand wider.",
    "volt":"The line hums with the power cut. Every switch is warm to the touch.",
    "aqua":"The basins have moved. Water stands where the floor was.",
    "thrum":"The roots have grown over the bells. The sound comes through the wood now, low and slow.",
    "draw":"The well is no deeper than it was. It feels deeper, and your light reaches half as far."}
for el,line in CH.items():
    conv(f"kt_{el}_changed",f"King's Trial, {el}: the room as it is now. One narration card, played on entry before kt_{el}_enter (pacing fix P4).","c",[
     N("c","Narration",line)],f"King's Trial ({el})","Entering the labyrinth for the second pass, before the King's charge","Narration")
PSD={"aqua":"It is wet to the touch.","draw":"It makes no sound when you knock.","hoarfrost":"Frost has grown over the handle.","pyre":"It is warm.","thrum":"It hums a note lower than the room.","volt":"The hinge sparks.","dawnlight":"It is the colour of the slow sun."}
PS={"pyre":"Temperance","hoarfrost":"Chastity","volt":"Diligence","aqua":"Kindness","thrum":"Charity","draw":"Humility","dawnlight":"Patience"}
for el,v in PS.items():
    conv(f"ps_{el}_door",f"The player's own step, {el}. The room itself is filled from personal_steps.json. This file is the door only.","door",[
     N("door","Narration","Where the old King stood, there is a second door. It has your shape. "+PSD[el],options=[
      O("Open it.","open",need=[f"tree.{el}.tier5"]),
      O("Touch it.","locked",need=[f"!tree.{el}.tier5"])]),
     N("open","Narration","Your own light walks through ahead of you."),
     N("locked","Narration","The seal doesn't answer you yet.")],f"Personal step ({el})","After the King's Trial is passed, at the second door","Narration")
write(["/mnt/project-files/v9-plan/scripts/kings_trials","/home/user/oriid-s-obsidian-library/Claude/scripts/kings_trials"],"King's Trials and personal-step doors: when each plays","PLAY_WHEN.md")
