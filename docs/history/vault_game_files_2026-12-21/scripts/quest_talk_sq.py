# Side quest dialogue, batch 1: the 21 district side quests (all open in Acts 1 and 2). 2026-12-04, coordinator relay 01:28Z.
# Each quest already has its hook (scripts/side.py -> side_quests/sq_<id>.json). Nothing set the quest's step flags, so the
# quests could not finish. This file writes the rest, in the game's voice:
#   qd_<sq>_work  the mid-quest beat. Plays once the hook is taken. Sets quest.<sq>.do. A fight quest ends on the lead-in.
#   qd_<sq>_turn  the turn-in. Plays after the work beat (and, for a fight quest, once encounter.<enc>.won or .spared holds).
#                 The Lantern and Iron ways are both here (District_side_quests_v1 rule). Sets quest.<sq>.finish.
#   qd_<sq>_act4  the Act 4 version for the story-changed quests (need: act4.districts_dark, BUILD HOOK: the district state).
# Sources: story/District_side_quests_v1_OPTION.md, scripts/side.py (hooks), code/quests/encounters_index.json (fight steps).
import os, re, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import N, O, conv, write, BAD, no_three, OUT, PLAY
HERE=os.path.dirname(os.path.abspath(__file__)); ROOT=os.path.dirname(HERE)
X=BAD+[re.compile(p,re.I) for p in [r"\bfavou?r\b",r"\bcolou?r\b",r"\bposture\b",r"\bcombo\b",r"\blamp-?bearer\b",r"\bblood\b",
  r"\b(temperance|chastity|diligence|kindness|charity|humility|patience)\b",r"\b(Celestial|prison|vessel|Unknown|Ramiris|Wade|regression)\b",
  r"\b[\w']+,\s+[\w']+,\s+(and\s+|or\s+)?[\w']+\b"]]
CHILD_SPOIL=re.compile(r"\b(Almoner|Shepherd|Chandler|Mender|Reader|Cult|cult|priest|Thrall|thrall)\b")
A4="act4.districts_dark"   # BUILD HOOK: true once the districts go dark (ws.district.<id>.state>=locked_down)
ENC=lambda sq: f"encounter.enc_sq_{sq}.won|encounter.enc_sq_{sq}.spared"
ERR=[]
L=[]  # (file id, quest, kind) for the doc
def F(fid,sq,kind,comment,nodes,when,speaker,need,child=False):
    for n in nodes:
        for t in [n["line"]]+[o["text"] for o in n.get("options",[])]:
            try:
                for b in X: assert not b.search(t),(fid,t,b.pattern[:20])
                no_three(fid,t); assert len(t)<=170,(fid,len(t),t)
                if child: assert not CHILD_SPOIL.search(t),(fid,"child spoiler",t)
            except AssertionError as e: ERR.append(e.args)
    conv(fid,comment,nodes[0]["id"],nodes,"side quest "+sq,when,speaker,need=need); L.append((fid,sq,kind,when))
def S(sq,*fl): return [f"quest.{sq}.{f}" for f in fl]
NA="Narration"

# ================= Lumen Ring =================
sq="sq_lumen_hours"; G="Pillar keeper"
F(f"qd_{sq}_work",sq,"work","Act 1, child. Reading the shadow marks on the Lumen pillar for the keeper.",[
 N("a",NA,"The pillar's shadow lies across the steps. Notches are cut into the stone where it falls, one for every hour.",next="b"),
 N("b",G,"Where's the tip of the shadow now? Which notch?",options=[O("The one with the little star.","c"),O("Between two. I can't tell.","d")]),
 N("c",G,"The star. Then it's the trade hour. The bells will start in a breath. Listen.",next="e"),
 N("d",G,"Between is an hour too. Halfway. You call it 'the turn'. Nobody teaches that anymore.",next="e"),
 N("e",NA,"Down in the market, a bell starts, right where she said it would.",options=[O("Keep reading.","f",set=S(sq,"do"))]),
 N("f",G,"Stay till the lights come on. That's the last mark, and the best one.")],
 "After sq_lumen_hours, once sq.lumen_hours.on is set; plays at the pillar steps","Pillar keeper",need=["sq.lumen_hours.on"],child=True)
F(f"qd_{sq}_turn",sq,"turn","Act 1, child. Dusk at the pillar: the keeper teaches the hour-marks.",[
 N("a",NA,"The shadow reaches the last notch. All along the Ring the halo lights come on at once.",next="b"),
 N("b",G,"That's the dusk mark. The lights always follow it. Now you know when they'll change, wherever you are.",next="c"),
 N("c",G,"I'll find my glasses one day. Till then, the city has your eyes.",options=[
   O("I'll come back tomorrow.","d",set=S(sq,"finish")+["sq.lumen_hours.marks"],road="lantern"),
   O("Can I keep a notch for myself?","e",set=S(sq,"finish")+["sq.lumen_hours.marks"],road="iron")]),
 N("d",G,"Do. I'll keep the steps warm."),
 N("e",G,"Ha. Take the little star. Nobody else ever looks at it.")],
 "After qd_sq_lumen_hours_work, at dusk","Pillar keeper",need=S(sq,"do"),child=True)

sq="sq_lumen_arcade"; G="Arcade stall-keeper"; LD="The lender"
F(f"qd_{sq}_work",sq,"work","Acts 2 to 3. The lender's office over the arcade. Lantern: talk a new deal. Iron: the back room.",[
 N("a",LD,"You've come about my three little stalls. Sit. Everyone sits.",options=[
   O("They can't pay at this rate. Give them a year.","b",need=["sq.lumen_arcade.talk"],road="lantern"),
   O("What's in your back room?","c",road="iron"),
   O("Just looking.","x")]),
 N("b",LD,"A year. Do you know what a year costs? ...Fine. A year, at half the rate, if they sell through me.",next="d"),
 N("c",NA,"Behind the curtain: crates of grey horn, sawn from things that were never animals. A buyer's mark is chalked on each lid, a crook.",next="c2"),
 N("c2",LD,"Horn's horn. Somebody buys it. I don't ask what for, and neither will you.",next="d"),
 N("d",NA,"Boots on the stair below. He has called his men.",options=[O("Let them come.","e",set=S(sq,"do"))]),
 N("e",LD,"Nothing personal. I'm a patient man. They aren't."),
 N("x",LD,"Then look somewhere else.")],
 "Once sq.lumen_arcade.on is set, at the lender's office over the arcade","The lender",need=["sq.lumen_arcade.on"])
F(f"qd_{sq}_turn",sq,"turn","Acts 2 to 3. The stall-keepers after the fight with the lender's men.",[
 N("a",G,"His men came down the stair like a sack of bricks. Was that you?",options=[
   O("He'll take half the rate, for a year.","b",set=S(sq,"finish")+["sq.lumen_arcade.deal"],road="lantern",standing={"court":1}),
   O("He sells horn. The buyer marks his crates with a crook.","c",set=S(sq,"finish")+["sq.lumen_arcade.horn","hunt.shepherd.hint"],road="iron")]),
 N("b",G,"Half. I can live on half. My mother will want to kiss you. Don't let her."),
 N("c",G,"A crook. Like a herdsman. ...I know who buys like that. Everyone does, and nobody says it.")],
 "After the work beat, once the lender's men are beaten (enc_sq_sq_lumen_arcade)","Arcade stall-keeper",need=S(sq,"do")+[ENC(sq)])

sq="sq_lumen_halo"; G="Lamplighter"
F(f"qd_{sq}_work",sq,"work","Act 1 onward. The lamp round on the halo viaduct.",[
 N("a",NA,"The viaduct runs in a ring above the city. Wind pulls at your sleeves. Below, the Lumen pillar hums.",next="b"),
 N("b",G,"Left to right. Wick first, then the flame. Don't look down. Look along.",options=[O("Light the next one.","c")]),
 N("c",G,"There. You've got a lighter's hand. Mine shook like that once. Then one day it didn't.",next="d"),
 N("d",G,"When my father did this round, the whole halo was lit by one man before the bells finished.",options=[O("Then let's beat the bells.","e",set=S(sq,"do"))]),
 N("e",G,"Ha! Go on, then. Forty lamps.")],
 "Once sq.lumen_halo.on is set, on top of the halo viaduct","Lamplighter",need=["sq.lumen_halo.on"])
F(f"qd_{sq}_turn",sq,"turn","Act 3. The same round, after the lamps go false: Skirlers roost on the viaduct (enc_sq_sq_lumen_halo).",[
 N("a",G,"They roosted on my lamps. Shrieking things. You walked the whole round through them.",next="b"),
 N("b",G,"Half the lamps burn wrong now anyway. White and cold. That isn't fire.",options=[
   O("Light them the old way, with a wick.","c",set=S(sq,"finish")+["sq.lumen_halo.wick"],road="lantern"),
   O("Leave the cold ones. Mark them for the Guard.","d",set=S(sq,"finish")+["sq.lumen_halo.marked"],road="iron",standing={"guard":1})]),
 N("c",G,"Wick and tallow. My father would laugh. ...Thank you."),
 N("d",G,"Marked. Someone should know which lamps lie.")],
 "Act 3, once the Skirlers on the round are beaten","Lamplighter",need=S(sq,"do")+[ENC(sq)])
F(f"qd_{sq}_act4",sq,"act4","Act 4. The halo is the last light in the centre. Keep it lit for one night.",[
 N("a",G,"Everything's dark but us. If the halo goes out, the centre goes with it.",next="b"),
 N("b",G,"One night. Tallow's short, wicks are shorter. Every lamp you keep alive, somebody down there can see by.",options=[
   O("We'll keep it lit.","c",set=["sq.lumen_halo.act4.kept"],road="lantern"),
   O("Take the tallow for the gates instead.","d",set=["sq.lumen_halo.act4.oil"],road="iron")]),
 N("c",G,"Then don't look down. Look along."),
 N("d",G,"...Gates. Yes. Light's no use to the dead. Take it.")],
 "Act 4, at the foot of the viaduct, once sq_lumen_halo is finished","Lamplighter",need=["quest.sq_lumen_halo.finish",A4])

# ================= Citadel Spine =================
sq="sq_spine_kit"; G="Guard recruit"
F(f"qd_{sq}_work",sq,"work","Act 1, child. Finding the recruit's helmet on the Spine stair.",[
 N("a",NA,"Two hundred steps. Under the ninety-first, wedged in a crack in the stone: something dented and shiny.",options=[O("Pull it out.","b",set=S(sq,"do"))]),
 N("b",NA,"A helmet. Somebody has scratched a name inside it badly. Then scratched it out and done it again.")],
 "Once sq.spine_kit.on is set, on the Spine stair","Narration",need=["sq.spine_kit.on"],child=True)
F(f"qd_{sq}_turn",sq,"turn","Act 1, child. Giving the helmet back.",[
 N("a",G,"That's it! That's my... how did you even...",options=[
   O("It was under the ninety-first step.","b",set=S(sq,"finish")+["sq.spine_kit.owed"],road="lantern"),
   O("You owe me now. You said.","c",set=S(sq,"finish")+["sq.spine_kit.owed"],road="iron")]),
 N("b",G,"The ninety-first. I'll remember. I'll remember you, too."),
 N("c",G,"I did say. And I meant it. Whatever you need, one day. A door. Anything.")],
 "After the helmet is found","Guard recruit",need=S(sq,"do"),child=True)

sq="sq_spine_bell"; G="Bell-keeper"
F(f"qd_{sq}_work",sq,"work","Acts 2 to 3. Counting the bell with the keeper, and finding where the message goes.",[
 N("a",G,"Noon. Eleven rings, then one more, late. That's 'back stair, no patrol'.",next="b"),
 N("b",G,"Somebody hears it and comes. I've never seen who. I never wanted to.",options=[
   O("Then I'll see for you.","c",need=["sq.spine_bell.asked"],road="lantern"),
   O("Aldric's men can wait at the back stair.","d",need=["sq.spine_bell.report"],road="iron"),
   O("Ring it. I'll watch.","c")]),
 N("c",NA,"The extra ring goes out. On the back stair, two hooded figures start up toward the bell loft.",options=[O("Cut them off.","e",set=S(sq,"do"))]),
 N("d",NA,"The extra ring goes out. Two hooded figures start up the back stair. Aldric's men are still a street away.",options=[O("Don't wait for them.","e",set=S(sq,"do"))]),
 N("e",G,"Don't hurt the young one. Please. If one's young.")],
 "Once sq.spine_bell.on is set, in the bell loft at noon","Bell-keeper",need=["sq.spine_bell.on"])
F(f"qd_{sq}_turn",sq,"turn","Acts 2 to 3. After the messengers are caught on the back stair (enc_sq_sq_spine_bell).",[
 N("a",NA,"One messenger is down. The other has pulled his hood back. He has the bell-keeper's jaw.",next="b"),
 N("b",G,"Teo. Oh, Teo.",options=[
   O("Take him home. I didn't see this.","c",set=S(sq,"finish")+["sq.spine_bell.son_out"],road="lantern"),
   O("He goes to Aldric. You both do.","d",set=S(sq,"finish")+["sq.spine_bell.handed"],road="iron",standing={"guard":1})]),
 N("c",G,"I'll ring true from now on. Every count. Whoever pulls the big lever one day, I'll ring for them."),
 N("d",G,"...Yes. That's fair. That's what I'd do, if he were somebody else's.")],
 "After the messengers on the back stair are beaten","Bell-keeper",need=S(sq,"do")+[ENC(sq)])

sq="sq_spine_names"; G="Guard widow"
F(f"qd_{sq}_work",sq,"work","Any act. Carving a name of the player's own on the Spine stair.",[
 N("a",NA,"The stair wall is covered in small names cut close together. Some are fresh. Some have been worn smooth by hands.",options=[
   O("Carve the name of someone you lost.","b",set=S(sq,"do")+["sq.spine_names.own"]),
   O("Just read them.","c",set=S(sq,"do"))]),
 N("b",NA,"The chisel is cold. The letters come out crooked, the way they always do.",next="d"),
 N("c",NA,"So many of them share the same last day.",next="d"),
 N("d",G,"Nobody here asks who they were. The stone keeps them either way.")],
 "After sq_spine_names, any later visit to the names wall","Guard widow",need=None)
F(f"qd_{sq}_turn",sq,"turn","Any act. The widow's last word; the Epilogue shows the stair as the player left it.",[
 N("a",G,"I come every week. I used to come to cry. Now I come to keep the dust off.",options=[
   O("I'll keep the dust off with you.","b",set=S(sq,"finish"),road="lantern"),
   O("The stone doesn't need us.","c",set=S(sq,"finish"),road="iron")]),
 N("b",G,"Then bring a cloth next time."),
 N("c",G,"No. We need it, though.")],
 "After the work beat, the next time the player passes the names wall","Guard widow",need=S(sq,"do"))

# ================= Crown Terraces =================
sq="sq_crown_son"; G="House son"; P="Veyra gate porter"
F(f"qd_{sq}_work",sq,"work","Act 2, teen. Carrying the letter to the Veyra gate. If the player read it first, they know it ends the contract.",[
 N("a",P,"A letter for the house? From him? Give it here.",options=[
   O("Hand it over sealed.","b",set=S(sq,"do")),
   O("It says he won't marry her. Thought you should know.","c",need=["sq.crown_son.read"],set=S(sq,"do")+["sq.crown_son.told"])]),
 N("b",P,"Sealed and all. She'll read it in the garden, and then the shouting starts."),
 N("c",NA,"The porter's face does something complicated.",next="c2"),
 N("c2",P,"Then she'll be glad. She wrote him the same letter last week. His porter must have burned it.")],
 "Once sq.crown_son.on is set, at the Veyra gate","Veyra gate porter",need=["sq.crown_son.on"])
F(f"qd_{sq}_turn",sq,"turn","Act 2, teen. Back with the House son.",[
 N("a",G,"Well? Did she shout?",options=[
   O("She'd written you the same letter.","b",need=["sq.crown_son.told"],set=S(sq,"finish"),road="lantern"),
   O("It's delivered. That's all I know.","c",set=S(sq,"finish"),road="iron")]),
 N("b",G,"She... what? Then we were both too scared to say it. That's almost funny. That's almost a reason to marry her."),
 N("c",G,"Delivered. Good. Then whatever happens, I said it.")],
 "After the letter reaches the Veyra gate","House son",need=S(sq,"do"))

sq="sq_crown_credit"; G="House steward"
F(f"qd_{sq}_work",sq,"work","Acts 2 to 3. The three Houses' books. The steward's House is the one picked at the hook.",[
 N("a",NA,"Three counting rooms, three sets of books. The Solari count in gold leaf. Veyra counts in ore. Thalor counts twice.",next="b"),
 N("b",NA,"The numbers don't lie, but one House's do. Its lamp credit is spent three times over, on lamps nobody has lit.",options=[O("Take the proof to the steward.","c",set=S(sq,"do"))]),
 N("c",NA,"On the way out, a House's hired men are waiting in the stairwell. They want the ledger back.")],
 "Once sq.crown_credit.on is set, in the House counting rooms","Narration",need=["sq.crown_credit.on"])
F(f"qd_{sq}_turn",sq,"turn","Acts 2 to 3. The steward pays. The House the player helped most leads the Factor Test.",[
 N("a",G,"You got out with it. Good. Let me see. ...Oh. Oh, that's very bad for them. Very good for us.",options=[
   O("Use it to make them pay their lamp debts.","b",set=S(sq,"finish")+["sq.crown_credit.lamps"],road="lantern",standing={"court":1}),
   O("Use it however you like. Pay me.","c",set=S(sq,"finish")+["sq.crown_credit.paid"],road="iron",standing={"court":1})]),
 N("b",G,"Lamp debts. To the lower city. ...We'll say it was our idea."),
 N("c",G,"Spoken like a Terrace child. Here. Our House remembers who helped it first.")],
 "After the House's hired men are beaten (enc_sq_sq_crown_credit)","House steward",need=S(sq,"do")+[ENC(sq)])

sq="sq_crown_garden"; G="Gardener"
F(f"qd_{sq}_work",sq,"work","Act 1 to 3, child. Tag in the Terrace garden.",[
 N("a",NA,"Lower-city children drop over the gate one by one. The gardener turns his back and prunes something very slowly.",next="b"),
 N("b",NA,"A girl tags you and runs. 'You're it!'",options=[O("Chase her.","c",set=S(sq,"do"))]),
 N("c",NA,"Round the fountain, under the roses, over a bench a lord once sat on. Nobody falls. Nobody gets caught for a long time.")],
 "Once sq.crown_garden.on is set, in the Terrace garden","Narration",need=["sq.crown_garden.on"],child=True)
F(f"qd_{sq}_turn",sq,"turn","Act 1 to 3, child. The gardener, as the children go back over the gate.",[
 N("a",G,"Time's up. The steward walks at the bell.",options=[
   O("Can we come back?","b",set=S(sq,"finish"),road="lantern"),
   O("What if he sees us?","c",set=S(sq,"finish"),road="iron")]),
 N("b",G,"I don't see children on that gate. I never have."),
 N("c",G,"Then he'll see a gardener who doesn't see anything. I'm very good at it.")],
 "After the game of tag","Gardener",need=S(sq,"do"),child=True)
F(f"qd_{sq}_act4",sq,"act4","Act 4. The House closes the garden gate on people fleeing the dark districts.",[
 N("a",NA,"The gate is chained. On the far side, people press against it with bundles and children. On this side, House guards.",next="b"),
 N("b",G,"I told them. I told them they'd climb it anyway. They had me lock it.",options=[
   O("Open it. Now.","c",set=["sq.crown_garden.act4.opened"],road="iron"),
   O("Buy it open from the steward.","d",set=["sq.crown_garden.act4.bought"]),
   O("Hold it open with me.","e",set=["sq.crown_garden.act4.held"],road="lantern")]),
 N("c",NA,"The chain parts. The guards look at you, then at each other, and step back."),
 N("d",G,"He'll take it. He'd sell the roses if the price was right."),
 N("e",G,"Ha. Like old times. I didn't see a thing.")],
 "Act 4, at the garden gate","Gardener",need=["quest.sq_crown_garden.finish",A4])

# ================= Inkward =================
sq="sq_ink_pages"; G="Scholar"; ST="Student"
F(f"qd_{sq}_work",sq,"work","Act 2. Catching the page-cutter: a student paid by the Reader.",[
 N("a",NA,"Late in the stacks. A lamp is lit where no lamp should be. A student kneels over an open book with a thin blade.",next="b"),
 N("b",ST,"Don't. Please. They pay me a mark a page. My mother's in the Almoner's book.",options=[
   O("Who pays you?","c",set=S(sq,"do")),
   O("Give me the blade.","c",set=S(sq,"do"))]),
 N("c",ST,"A man with ink on his cuffs. He only wants the pages with the old script. I don't even know what they say.")],
 "Once sq.ink_pages.on is set, in the archive stacks at night","Student",need=["sq.ink_pages.on"])
F(f"qd_{sq}_turn",sq,"turn","Act 2. Turn him in, or turn him round (he cuts blanks and reports back).",[
 N("a",G,"Did you find them? The cutter?",options=[
   O("A student. He'll cut blanks now, and tell us who buys.","b",set=S(sq,"finish")+["sq.ink_pages.turned","sq.ink_reading.cutter_found"],road="lantern"),
   O("A student. Here's his name.","c",set=S(sq,"finish")+["sq.ink_pages.turned_in","sq.ink_reading.cutter_found"],road="iron")]),
 N("b",G,"A spy in the spy's pocket. How very Inkward of you."),
 N("c",G,"The masters will deal with him. Loudly, I expect.")],
 "After the cutter is found","Scholar",need=S(sq,"do"))

sq="sq_ink_copyist"; G="Old copyist"
F(f"qd_{sq}_work",sq,"work","Acts 2 to 3. The second and third fragments. The third is in the First King's script.",[
 N("a",G,"The second fragment. A tax roll. Dull, and it must still be perfect.",options=[O("Copy it.","b")]),
 N("b",G,"Good. Better than good. Come back for the last one. It's the one I've been afraid of.",next="c"),
 N("c",NA,"The third fragment is in a script you've never learned. You can read it anyway. The letters line up into words as you look.",options=[O("Copy it, and read it aloud.","d",set=S(sq,"do"))]),
 N("d",NA,"'The doors were made to open for one hand. Not ours. Not yet.'")],
 "Once sq.ink_copyist.on is set, at the copyist's desk across two visits","Old copyist",need=["sq.ink_copyist.on"])
F(f"qd_{sq}_turn",sq,"turn","Acts 2 to 3. The copyist hears the player read the King's script. Leads to the Reader's Door.",[
 N("a",G,"Nobody's read that script for four hundred years. Some of us say we can. We lie.",next="b"),
 N("b",G,"There's a door under the archive. The Reader wants what's behind it. You, he'd want more.",options=[
   O("Then keep my name out of his hearing.","c",set=S(sq,"finish")+["sq.ink_copyist.read"],road="lantern"),
   O("Then show me the door.","d",set=S(sq,"finish")+["sq.ink_copyist.read","faction.scholars.door_hint"],road="iron")]),
 N("c",G,"I'm old. I forget names. Yours first."),
 N("d",G,"The old stacks. Under the dead shelf. Don't go alone.")],
 "After the third fragment","Old copyist",need=S(sq,"do"))

sq="sq_ink_reading"; G="Reading teacher"; W="Thin man"
F(f"qd_{sq}_work",sq,"work","Acts 2 to 4. Watching the door; the watcher is the Reader's man. In Act 3 they come to burn it unless the cutter was found.",[
 N("a",NA,"Noon. A thin man with ink on his cuffs leans in the doorway across the lane, reading nothing.",options=[
   O("Ask him what he wants.","b"),O("Follow him when he leaves.","c")]),
 N("b",W,"Me? I like to hear children read. It's very... instructive. Who's teaching them, exactly?",next="d"),
 N("c",NA,"He walks to a chandlery, buys four bundles of tallow candles, and walks back.",next="d"),
 N("d",G,"Candles. In Inkward. Everything here is paper.",options=[O("Then we stand at the door.","e",set=S(sq,"do"))]),
 N("e",NA,"When the bells ring the evening hour, torches come down the lane.")],
 "Once sq.ink_reading.on is set, at noon by the reading room (Act 3 if the cutter was not found)","Narration",need=["sq.ink_reading.on"])
F(f"qd_{sq}_turn",sq,"turn","Acts 2 to 3. After the fire is kept off the reading room (enc_sq_sq_ink_reading).",[
 N("a",G,"The door's scorched. The primer isn't. Twelve children went home and not one of them knows how close it was.",options=[
   O("Keep teaching. I'll come by at noon.","b",set=S(sq,"finish"),road="lantern"),
   O("Teach somewhere he doesn't know.","c",set=S(sq,"finish")+["sq.ink_reading.moved"],road="iron")]),
 N("b",G,"Then they'll learn faster, if only to show off for you."),
 N("c",G,"A cellar, then. Children read well in cellars. Nobody tells them to sit up.")],
 "After the torches are beaten off","Reading teacher",need=S(sq,"do")+[ENC(sq)])
F(f"qd_{sq}_act4",sq,"act4","Act 4. The reading room becomes a shelter, or stays a ruin.",[
 N("a",G,"Families from the dark streets are sleeping under the benches. The primer's become a pillow.",options=[
   O("Let them stay. Find blankets.","b",set=["sq.ink_reading.act4.shelter"],road="lantern"),
   O("It can't be held. Send them to the Citadel.","c",set=["sq.ink_reading.act4.ruin"],road="iron")]),
 N("b",G,"I'll teach the ones who can't sleep."),
 N("c",G,"...You're right. Paper burns. Go on, I'll lead them.")],
 "Act 4, at the reading room, once sq_ink_reading is finished","Reading teacher",need=["quest.sq_ink_reading.finish",A4])

# ================= Warrenrow =================
sq="sq_warren_shelter"; G="Shelter child"
F(f"qd_{sq}_work",sq,"work","Act 1, child. Inside the debt-shelter.",[
 N("a",NA,"Inside: a long room, low beds, a stove. Six children look up from a game played with bottle caps.",next="b"),
 N("b",G,"This is ours. Grown-ups don't know the knock. Some do. The good ones.",options=[O("Can I play?","c",set=S(sq,"do"))]),
 N("c",G,"Only if you lose the first one. That's the rule.")],
 "Once sq.warren_shelter.known is set, inside the shelter","Shelter child",need=["sq.warren_shelter.known"],child=True)
F(f"qd_{sq}_turn",sq,"turn","Act 1, child. Leaving the shelter.",[
 N("a",G,"You lost the first one. Good. You can come back.",options=[
   O("I won't tell anyone the knock.","b",set=S(sq,"finish"),road="lantern"),
   O("What if someone bad learns it?","c",set=S(sq,"finish"),road="iron")]),
 N("b",G,"We know. We'd have changed it already."),
 N("c",G,"Then we change it. We've changed it nine times.")],
 "After the game of caps","Shelter child",need=S(sq,"do"),child=True)

sq="sq_warren_walls"; G="Warrenrow neighbour"
F(f"qd_{sq}_work",sq,"work","Acts 1 to 2. The three houses with sounds in the walls. Each is a Rabbit Folk listening post.",[
 N("a",NA,"Ear to the plaster. Something on the other side breathes, then goes very still.",next="b"),
 N("b",NA,"The second house: a small hole low in the wall, plugged with moss. The third: the same, and a long ear's shadow inside.",options=[
   O("Tap twice, gently.","c",set=S(sq,"do"),road="lantern"),
   O("Mark the holes for the Guard.","d",set=S(sq,"do")+["sq.warren_walls.marked"],road="iron")]),
 N("c",NA,"After a moment, two taps come back. Then nothing."),
 N("d",NA,"Chalk crosses on three walls. Somewhere behind them, something hurries away.")],
 "Once sq.warren_walls.on is set, in the three houses","Narration",need=["sq.warren_walls.on"])
F(f"qd_{sq}_turn",sq,"turn","Acts 1 to 2. Back with the neighbour. Keeping quiet opens the Listening Well kindly; reporting brings the dogs.",[
 N("a",G,"Well? Is it rats? Tell me it's rats.",options=[
   O("It's rats. Leave them be and they'll leave you be.","b",need=["!sq.warren_walls.marked"],set=S(sq,"finish")+["rabbit.listening_well.kind"],road="lantern"),
   O("It isn't rats. The Guard should look.","c",set=S(sq,"finish")+["sq.warren_walls.guard"],road="iron",standing={"guard":1})]),
 N("b",G,"Rats. Polite rats. I can live with that."),
 N("c",G,"Then the dogs come. ...I almost liked the noise. It meant I wasn't alone in here.")],
 "After the three houses","Warrenrow neighbour",need=S(sq,"do"))
sq="sq_warren_bread"; G="Relief hall cook"
F(f"qd_{sq}_work",sq,"work","Act 1 to 3. Handing out bread; after the Almoner's ledger is found, the player sees who never came back.",[
 N("a",NA,"Forty in the line. Two rolls each, three for the little ones. The cook knows every name.",next="b"),
 N("b",G,"Where's Old Benno? He's never missed. And the Coyle girls. And...",next="c"),
 N("c",NA,"A woman in a grey apron writes in a ledger at the back, and for each missing name she draws a small neat line.",options=[O("Look at the ledger.","d",set=S(sq,"do"),need=["almoner.ledger.found"]),O("Keep handing out.","e",set=S(sq,"do"))]),
 N("d",NA,"Every line is a name that owed. Every name has a mark beside it, a little sheaf. The doors bolt behind you.",next="d2"),
 N("d2",NA,"Grey-aproned men come out of the kitchen, and they don't have bread."),
 N("e",G,"You've got good hands. Come back tomorrow. Bring someone. We're always short.")],
 "Once sq.warren_bread.on is set, in the relief hall","Relief hall cook",need=["sq.warren_bread.on"])
F(f"qd_{sq}_turn",sq,"turn","Acts 1 to 3. After the player gets out of the relief hall (enc_sq_sq_warren_bread), or simply after the hand-out early on.",[
 N("a",G,"What happened in there? They said a fight. In a bread hall.",options=[
   O("The names who don't come back are in her ledger.","b",need=["almoner.ledger.found"],set=S(sq,"finish")+["sq.warren_bread.told"],road="iron"),
   O("Don't send anyone else to that hall.","c",need=["almoner.ledger.found"],set=S(sq,"finish"),road="lantern"),
   O("Same time tomorrow?","d",need=["!almoner.ledger.found"],set=S(sq,"finish"))]),
 N("b",G,"Benno. The Coyles. ...I handed them their last roll and smiled."),
 N("c",G,"Then we feed them here. On the step. Out in the open."),
 N("d",G,"Same time. Bring someone.")],
 "After the work beat (and after the relief hall fight, if it happened)","Relief hall cook",need=S(sq,"do")+[ENC(sq)+"|!almoner.ledger.found"])
F(f"qd_{sq}_act4",sq,"act4","Act 4. The hall is a refuge the player keeps open, or the place Binders carry people from.",[
 N("a",G,"We took the hall back. Bread on one side, beds on the other. And at night, the things come to the windows.",options=[
   O("Board the windows. I'll keep it open.","b",set=["sq.warren_bread.act4.refuge"],road="lantern"),
   O("Empty it. Nobody sleeps where they hunt.","c",set=["sq.warren_bread.act4.emptied"],road="iron")]),
 N("b",G,"Boards and bread. I can do boards and bread."),
 N("c",G,"...Then we walk them to the Citadel tonight, all of them.")],
 "Act 4, at the relief hall, once sq_warren_bread is finished","Relief hall cook",need=["quest.sq_warren_bread.finish",A4])

# ================= Dustveil =================
sq="sq_dust_stair"; G="Narration"
F(f"qd_{sq}_work",sq,"work","Act 1, child. The stair behind the stall.",[
 N("a",NA,"The stair goes down into the dark. It smells of wet stone and old fruit. The cat sits halfway down, waiting.",options=[O("Follow it down.","b",set=S(sq,"do"))]),
 N("b",NA,"At the bottom: a small dry room. A blanket, a candle stub, a tin box. Somebody lived here once.")],
 "Once sq.dust_stair.known is set, behind the stall","Narration",need=["sq.dust_stair.known"],child=True)
F(f"qd_{sq}_turn",sq,"turn","Act 1, child. The tin box.",[
 N("a",NA,"In the tin box: a wooden spinning top and a drawing of a house with too many windows.",options=[
   O("Leave it as you found it.","b",set=S(sq,"finish"),road="lantern"),
   O("Take the top.","c",set=S(sq,"finish")+["sq.dust_stair.top"],road="iron")]),
 N("b",NA,"The cat curls up on the blanket. It's yours now, this room. Yours and the cat's."),
 N("c",NA,"It still spins. The cat watches it go round until it falls.")],
 "After the stair","Narration",need=S(sq,"do"),child=True)

sq="sq_dust_fence"; G="Syndicate crew boss"
F(f"qd_{sq}_work",sq,"work","Acts 2 to 3. Tracing the fence to the pens where he is kept as stock for the rite.",[
 N("a",NA,"He owed everyone. The last one he owed was a man in a brown cloak who paid in fresh coin, and walked him to the far cells.",next="b"),
 N("b",NA,"Past the cells, a yard of pens. People sit in them without a sound. Numbers are chalked on their foreheads.",next="c"),
 N("c",NA,"One of them is the fence. He sees you and doesn't dare call out.",options=[O("Open the pen.","d",set=S(sq,"do"))]),
 N("d",NA,"A horn blows somewhere above the yard.")],
 "Once sq.dust_fence.on is set, in the far cells","Narration",need=["sq.dust_fence.on"])
F(f"qd_{sq}_turn",sq,"turn","Acts 2 to 3. After the pens (enc_sq_sq_dust_fence). Bring him out, or bring the crews the proof.",[
 N("a",G,"You found him. Alive? In the pens? Who keeps people in pens?",options=[
   O("He's here. Get him somewhere safe.","b",set=S(sq,"finish")+["sq.dust_fence.saved"],road="lantern",standing={"undercroft":1}),
   O("Here's his chalk number. You know who did it now.","c",set=S(sq,"finish")+["sq.dust_fence.proof"],road="iron",standing={"undercroft":1})]),
 N("b",G,"We owe you. All three crews do, and they'll hate that."),
 N("c",G,"Then we stop blaming each other and start blaming them. That'll be loud.")],
 "After the pens are cleared","Syndicate crew boss",need=S(sq,"do")+[ENC(sq)])

sq="sq_dust_lamps"; G="Tapper"
F(f"qd_{sq}_work",sq,"work","Act 2. Running the stolen lamp-credit to the stalls, or spending it.",[
 N("a",NA,"Dustveil's lamps flicker on stolen credit. Then, one by one down the lane, they go dark.",next="b"),
 N("b",G,"That's not us. Somebody's cutting the lines at the junction box. Chandler's men.",options=[O("Then I'll stop them.","c",set=S(sq,"do"))]),
 N("c",G,"They carry hooks for the wires. Hooks work on necks too. Mind yours.")],
 "Once sq.dust_lamps.on is set, in the stall lanes at dusk","Tapper",need=["sq.dust_lamps.on"])
F(f"qd_{sq}_turn",sq,"turn","Act 2. After the lamp-cutters are beaten (enc_sq_sq_dust_lamps).",[
 N("a",G,"Lights are back. For tonight. They'll come again.",options=[
   O("Keep the stalls lit. Charge them nothing.","b",set=S(sq,"finish")+["sq.dust_lamps.lit"],road="lantern"),
   O("Charge what you like. Just keep them lit.","c",set=S(sq,"finish")+["sq.dust_lamps.lit"],road="iron")]),
 N("b",G,"Nothing. ...You're bad for business. Fine. Nothing."),
 N("c",G,"Now you talk like a Tapper.")],
 "After the lamp-cutters","Tapper",need=S(sq,"do")+[ENC(sq)])
F(f"qd_{sq}_act4",sq,"act4","Act 4. Dustveil is dark unless the player kept its lamps going.",[
 N("a",G,"Every district round us is black. We're lit. Folk are walking miles to stand under our lamps.",options=[
   O("Let them stand. Share the credit.","b",set=["sq.dust_lamps.act4.shared"],road="lantern"),
   O("Guard the junction box. Lights for those who hold the line.","c",set=["sq.dust_lamps.act4.guarded"],road="iron")]),
 N("b",G,"Shared light. We'll go broke by morning, and nobody will be eaten in the dark."),
 N("c",G,"Then we hold the box. Nobody cuts it twice.")],
 "Act 4, in Dustveil, once sq_dust_lamps is finished and sq.dust_lamps.lit is set","Tapper",need=["sq.dust_lamps.lit",A4])

# ================= Veinworks =================
sq="sq_vein_whistle"; G="Crane foreman"
F(f"qd_{sq}_work",sq,"work","Act 1, child. Learning the crane whistles (Tovik's household child learns all of them).",[
 N("a",G,"Two short, stop. Three short, run. One long, load coming down. Now you.",options=[O("Whistle them back.","b",set=S(sq,"do"))]),
 N("b",G,"Not bad. Lips like a crane hand. One more. Long and short and long again means 'look up'.")],
 "Once sq.vein_whistle.on is set, under the cranes","Crane foreman",need=["sq.vein_whistle.on"],child=True)
F(f"qd_{sq}_turn",sq,"turn","Act 1, child. The last whistle. Used later in the Volt crane-line fight to warn workers.",[
 N("a",NA,"High on a crane line a load starts to swing loose. Below it, a worker hasn't seen.",options=[
   O("Whistle: look up.","b",set=S(sq,"finish")+["sq.vein_whistle.learned"],road="lantern"),
   O("Whistle: run.","c",set=S(sq,"finish")+["sq.vein_whistle.learned"],road="iron")]),
 N("b",NA,"The worker looks up, sees it, and steps aside with a nod at you, like you're one of the crew."),
 N("c",NA,"Every worker on the floor runs. The load comes down on nothing. The foreman laughs till he coughs.")],
 "After the lesson","Narration",need=S(sq,"do"),child=True)

sq="sq_vein_shift"; G="Shift foreman"
F(f"qd_{sq}_work",sq,"work","Acts 2 to 3. Following the missing shift: the Almoner's list, then the Shepherd's convoy.",[
 N("a",NA,"At the relief hall, the three names have a neat line through them. At the convoy yard, three sets of tools lie in a cart with a crook chalked on it.",next="b"),
 N("b",NA,"The convoy pulls out at dusk, toward the pens. Its drivers wear brown.",options=[O("Stop the convoy.","c",set=S(sq,"do"))]),
 N("c",NA,"Something big rides in the last cart, under a tarp that breathes.")],
 "Once sq.vein_shift.on is set, from the relief hall to the convoy yard","Narration",need=["sq.vein_shift.on"])
F(f"qd_{sq}_turn",sq,"turn","Acts 2 to 3. After the convoy (enc_sq_sq_vein_shift). Leads into the Hulk hunt and the Almoner's Stand.",[
 N("a",G,"Their tools. Their names on her list. Where are they?",options=[
   O("Out past the wall, in pens. We can still get them out.","b",set=S(sq,"finish")+["sq.vein_shift.knows","hunt.almoner.hint"],road="lantern"),
   O("Stop asking. Arm your shift.","c",set=S(sq,"finish")+["sq.vein_shift.armed","hunt.almoner.hint"],road="iron")]),
 N("b",G,"Then I'm coming. Don't argue. I'm their foreman, I'm coming."),
 N("c",G,"...Hammers and pry bars. If anyone in brown walks onto my floor, they don't walk off it.")],
 "After the convoy","Shift foreman",need=S(sq,"do")+[ENC(sq)])

sq="sq_vein_gate"; G="Gatekeeper"
F(f"qd_{sq}_work",sq,"work","Act 2. Fixing the raid-gate winch before the Beast assault.",[
 N("a",G,"Pin's sheared. New one goes in there. Hold the drum while I hammer. Don't let go, whatever it says.",options=[O("Hold the drum.","b")]),
 N("b",NA,"The drum shudders. The pin goes in on the fourth blow. The winch turns, sweet as a mill.",next="c"),
 N("c",NA,"Out past the gate, the night starts giggling.",options=[O("They're here.","d",set=S(sq,"do"))]),
 N("d",G,"Then hold the gate till it shuts. The winch is quick now. Not that quick.")],
 "Once sq.vein_gate.on is set, at the raid-gate on the night of the Act 2 assault","Gatekeeper",need=["sq.vein_gate.on"])
F(f"qd_{sq}_turn",sq,"turn","Act 2. After the gate is held (enc_sq_sq_vein_gate).",[
 N("a",G,"Shut. Locked. Whatever's still out there can giggle at the iron.",options=[
   O("You fixed it. I just held the drum.","b",set=S(sq,"finish")+["sq.vein_gate.fixed"],road="lantern"),
   O("Next time, fix it before the night they come.","c",set=S(sq,"finish")+["sq.vein_gate.fixed"],road="iron")]),
 N("b",G,"Held the drum and the gate. I'll buy the drink. You'll buy the next."),
 N("c",G,"Fair. Fair. I'll grease it every week from now on.")],
 "After the raid-gate is held","Gatekeeper",need=S(sq,"do")+[ENC(sq)])
F(f"qd_{sq}_act4",sq,"act4","Act 4. The gate decides whether Veinworks keeps its power for the city.",[
 N("a",G,"Crystal works are still turning behind this gate. If it opens, the city's last power goes with it.",options=[
   O("Keep it shut. The city needs the power.","b",set=["sq.vein_gate.act4.power"],road="iron"),
   O("Open it for the people outside.","c",set=["sq.vein_gate.act4.opened"],road="lantern")]),
 N("b",G,"Shut it stays. And I'll hear them knock all night."),
 N("c",G,"...Then we run the works with whoever comes in. Hands are hands.")],
 "Act 4, at the raid-gate, once sq_vein_gate is finished","Gatekeeper",need=["quest.sq_vein_gate.finish",A4])

# ---------- write ----------
for e in ERR: print('LINT',e)
assert not ERR
OUTD=os.path.join(HERE,"quest_talk")
write([OUTD,"/mnt/project-files/v9-plan/scripts/quest_talk"],"Side quest dialogue, batch 1 (district quests): when each file plays","PLAY_WHEN.md")
import json
idx={}
for fid,sq,kind,when in L: idx.setdefault("q_"+sq,[]).append(fid)
json.dump({"draft":True,"about":"Quest id -> the dialogue files that carry its steps (work beat, turn-in, Act 4 version). quests.py adds these to the quest's talk list.","quests":idx},open(os.path.join(OUTD,"index_batch1.json"),"w"),indent=1)
print("quests",len(idx),"files",len(L))
# ---------- doc ----------
D=["POSITION Side quest dialogue batch 1 (Claude): OPTION, paper only. Words are DRAFT for Luna.","",
"# Side and companion quest dialogue (v1, DRAFT): batch 1, the district side quests","",
"Claude, story thread, 2026-12-04 (coordinator relay 01:28Z). Made by `scripts/quest_talk_sq.py`; the files are in `scripts/quest_talk/` with `PLAY_WHEN.md`. `scripts/quests.py` adds them to each quest's talk list from `scripts/quest_talk/index_batch*.json`.","",
"**Why this was needed.** Each district quest had its hook (`side_quests/sq_*.json`), but nothing set its `quest.<id>.do` or `quest.<id>.finish` flags, so no district quest could finish. These files set them. Every turn-in keeps both ways (a Lantern answer and an Iron answer), and the ten quests with a fight step wait for `encounter.<enc>.won` or `.spared` before the turn-in.","",
"## Files","","| Quest | File | Kind | When it plays |","|---|---|---|---|"]
for fid,sq,kind,when in L: D.append(f"| `q_{sq}` | `{fid}` | {kind} | {when} |")
D+=["","## New flags and build hooks","",
"- `act4.districts_dark`: true once the districts go dark. The Act 4 versions need it. The quest files already read `ws.district.<id>.state>=locked_down`; the build can set this flag at the same moment.",
"- `almoner.ledger.found`: set when the Almoner hunt finds her ledger (the hunt's trail step, or `gf_almoner_ledger`). The relief hall turns into a fight only after it.",
"- Hints for the AI director to seed hunt trails early: `hunt.shepherd.hint` (Arcade Debts, Iron) and `hunt.almoner.hint` (The Short Shift).",
"- `rabbit.listening_well.kind` (What the Walls Hear, kept quiet) opens the Listening Well kindly. `sq.warren_walls.guard` brings the dogs.",
"- `faction.scholars.door_hint` (The Copyist's Hand) points to the Reader's Door. `sq.ink_reading.cutter_found` (Cut Pages) keeps the Act 3 fire away from the reading room if the build wants to gate it.",
"- Act 4 outcomes: `sq.<id>.act4.<outcome>` for the halo, the garden gate, the reading room, the relief hall, Dustveil's lamps and the raid-gate.","",
"## Friction","",
"- **Names on the Stair.** Katrina's Act 3 question about carving Wade's name stays with the Act 3 scenes; this batch keeps the stair quest to the player's own names.",
"- **The relief hall fight** only happens once the ledger is found. Before that the quest ends on the hand-out, so the turn-in accepts either.",
"- **The Spine recruit** says he'll hold a door one day. His Act 4 door is not written here; it belongs with the Act 4 siege scenes.",""]
open(os.path.join(ROOT,"story","Side_quest_dialogue_v1_OPTION.md"),"w").write("\n".join(D))
