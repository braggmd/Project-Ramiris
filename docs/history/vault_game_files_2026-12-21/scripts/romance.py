# The romance talks: the one place romance.<id> is set. Romance is a thread, never a gate (Companion arcs v1); its only weight is the shape Ramiris takes
# at the stalemate (ws.ramiris.shape, [Oriid Direct - 16:43 - 12/02/2026]). One romance at a time. Every line is a placeholder for Luna.
from lib import *
import lib
IDS=["saiya","kaelin","lirael","rhen","wade"]
def clear(me): return [f"romance.{o}=false" for o in IDS if o!=me]
R={"saiya":("Saiya","The fire's down to coals. She reaches for the pin and stops her hand, which means she's about to say something true.",
   "I don't do this. I want that on record. I sell things, and this isn't for sale.","Then don't sell it.","Fine. It's a gift. I'll hate it for a week. Sit closer.","Saiya's is the slowest (canon): companion.saiya.oath, camp talk 4 heard, and the Act 4 rite started"),
 "kaelin":("Kaelin Windreed","She's listening to the dark the way she listens to shards, head tilted.",
   "Every memory I've heard was someone else's. I'd like one of my own. With you in it.","Make one now.","She doesn't say anything. For once, nothing is talking to her at all.","companion.kaelin.oath and camp talk 4 heard"),
 "lirael":("Lirael Mossvein","She's pressed a seed into the ground by the fire and is waiting for it, which can take years.",
   "The grove I told you about. I meant it. I'd like to plant it with you, and stay to watch it.","Plant it with me.","Then we wait. Trees manage it. You'll learn. You'll learn.","companion.lirael.oath and camp talk 4 heard"),
 "rhen":("Rhen Windmane","He's watching the sky for weather that isn't coming.",
   "My line ends with me. I'd made my peace with that. I'm unmaking it now, a little.","Then don't make peace with it.","Clan custom is a song at a time like this. I can't sing. I'll owe you one.","companion.rhen.oath and camp talk 4 heard"),
 "wade":("Wade Merrick","He hasn't said a word all night. He doesn't now. He takes off one gauntlet and holds out his hand, palm up.",
   None,"Take his hand.","His grip is careful, like a man who knows exactly what his hands have done.","companion.wade (his side quest done) and his oath")}
# Luna RM review: one "later" and one "friend" reply per companion (Wade's are set below).
LATER={"saiya":"Not yet. Fine. I'll ask again when the fire's this low. I'm patient when it's worth it.","rhen":"Not yet's an answer. The road's long. I'll ask again somewhere with a better view.",
 "kaelin":"Not yet. I'll listen for when it changes.","lirael":"Not yet. Trees are slow too. I'll ask again in a season.","wade":""}
FRIEND={"saiya":"Then you're stuck with me the other way. I don't give that away cheap either.","rhen":"Then ride beside me the other way. That's worth something out here.",
 "kaelin":"All right. Then you're stuck with me the other way.","lirael":"All right. Roots grow sideways too.","wade":""}
WELL={"saiya":"Well? I'm not quoting you a price on this one.","rhen":"Well? Don't leave me sitting out in the wind.","kaelin":"Well? I'm listening for it.","lirael":"Well? Take your time. Just not all of it."}   # Luna voice pass 12/03
for cid,(who,set_,ask,yes,after,need) in R.items():
    nodes=[N("set",who,set_,next="ask" if ask else "pick")]
    if ask: nodes.append(N("ask",who,ask,next="pick"))
    nodes+= [N("pick",who,"He waits." if cid=="wade" else WELL[cid],options=[O(yes,"yes",set=[f"romance.{cid}"]+clear(cid)),O("Not yet.","later"),O("Let's stay as we are.","friend",set=[f"romance.{cid}.closed"])]),
     N("yes",who,after),N("later",who,LATER[cid]),N("friend",who,FRIEND[cid])]
    if cid=="wade":
        nodes[-2]=N("later",who,"He nods once and puts the gauntlet back on. He'll offer again. He doesn't say so."); nodes[-1]=N("friend",who,"He nods once. Then he stays by the fire anyway, which is how he says he's still yours, the other way.")
    conv(f"rm_{cid}_commit",f"The romance talk with {who}. Sets romance.{cid} and clears any other romance. Needs: {need}. Shows at most twice (the 'not yet' path asks again).","set",nodes,
     "Camp talks",f"At rest with {who}, after {need}, with romance.{cid}.spark (companions/rm_{cid}_spark), and not romance.{cid}.closed","%s"%who)
lib.write(["romance","/mnt/project-files/v9-plan/scripts/romance"],"Romance talks: when each conversation plays","PLAY_WHEN.md")
