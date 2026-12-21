# The Ice Range side-quest chains, plus field beats for the two secret gaps (2026-12-03, coordinator 21:19Z: gaps list item 2).
# Every other region has two chains in region_chains.py; the Ice Range had only its questline (rq_ice_*, the Frozen Toll).
# Talk files rc_<chain>_<n> and field beats rg_<chain>_* (same pattern as region_chains/ + region_field/), so quests.py builds q_rc_lake and q_rc_post.
# Twists use systems/World_chemistry_v1_OPTION.md; the blade alone always works. The lake chain ties into the hybrids' origin, the old colony
# cryo-animal stock [Oriid card 14:58 ET 12/02]. Writes scripts/ice_chains/. DRAFT, placeholders for Luna.
import os, sys, re
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import N, O, conv, write, no_three, BAD
HERE=os.path.dirname(os.path.abspath(__file__))
X=BAD+[re.compile(p,re.I) for p in [r"\bfavou?r\b",r"\bcolor\b",r"\bcombo\b",r"\bposture\b",r"\b(temperance|chastity|diligence|kindness|charity|humility|patien(ce|t)|virtue)\b"]]
def lint(w,s):
    for b in X: assert not b.search(s),(w,s)
    no_three(w,s)
NA="Narration"
def scene(id,comment,sc,when,need,speaker,spec):
    """spec: (node id, who, line, next) where next is a node id, None, or a list of (text, goto, set, heart)."""
    nodes=[]
    for nid,who,line,nx in spec:
        lint(id,line)
        if isinstance(nx,list):
            for o in nx: lint(id,o[0])
            nodes.append(N(nid,who,line,options=[O(t,g,set=s,heart=h) for t,g,s,h in nx]))
        else: nodes.append(N(nid,who,line,next=nx))
    conv(id,comment,spec[0][0],nodes,sc,when,speaker,need=need)
def cards(id,sc,c,lines,when,need=None,speaker=None):
    scene(id,c,sc,when,need,speaker or lines[0][0],[(f"n{i}",w,l,(f"n{i+1}" if i+1<len(lines) else None)) for i,(w,l) in enumerate(lines)])

# ======================= Ice Range chain 1: The Lake Under the Lake =======================
S="Ice Range chain: The Lake Under the Lake"; M="Maren Holt"
scene("rc_lake_1","Step 1: the ice fishers at Greyglass Lake. Maren's son Tobin went out to the far holes and did not come back. Sets rc.lake.on.",S,
 "At Greyglass Lake in the Ice Range, end of Act 1 onward, after the Ice Dungeon",None,M,[
 ("a",NA,"Ice fishers' huts on a lake frozen white to the far shore. Most of the fishing holes have frozen over in the night, in neat round lids.","b"),
 ("b",M,"Holes don't close that fast. Not in one night. Something under there wants them shut.","c"),
 ("c",M,"My boy Tobin went out to the far holes at dawn. His sledge is still there. He isn't.",[
   ("I'll find him.","y",["rc.lake.on"],None),("What's under the lake?","w",["rc.lake.on"],None)]),
 ("y",M,"Go round the dark ice. It's thin where it's dark. Everybody knows that, and Tobin knows it best.",None),
 ("w",M,"Water, the elders say. Before that, the colony. My grandmother said there were lights down there once, when the ice was clear. Bring him home.",None)])
cards("rg_lake_holes",S,"Field beat: the far holes. Fresh-frozen lids; frost seals a hole, fire or a heavy blow opens one; the ice thaws back in about 45 s.",[
 (NA,"Tobin's sledge sits by the farthest hole. The lid on it is thin new ice with scratches on the underside."),
 (NA,"Someone tried to get out this way. From below.")],"Reaching the far holes with rc.lake.on",need=["rc.lake.on"])
cards("rg_lake_shaft",S,"Twist: a colony shaft under the ice. The ladder is frozen colony steel; frost makes the rungs brittle for 8 s, so the player climbs down slowly or uses Hoarfrost to freeze the water at the bottom into a floor.",[
 (NA,"Under the hole, a shaft of smooth grey metal goes straight down into black water. A ladder runs down the side, furred with frost."),
 (NA,"At the bottom the water has been frozen flat, like a floor somebody laid for themselves.")],"Opening the far hole with rc.lake.on",need=["rc.lake.on"])
cards("rg_lake_vault",S,"Field beat: the cryo vault. Rows of frosted pods with animals asleep inside; Cult adepts loading pods onto a sledge; Tobin tied to a pillar. A fight; the adepts' crate locks are colony metal, so frost then a blow breaks them.",[
 (NA,"A long cold hall under the lake. Rows of frosted glass pods, and in every pod an animal you have no name for, curled up asleep."),
 (NA,"Three grey robes are loading pods onto a sledge. Tobin is tied to a pillar with his own fishing line, furious."),
 ("Tobin Holt","They're taking them up to make the wrong things out of. I saw the papers. Get me loose!")],
 "Entering the vault with rc.lake.on",need=["rc.lake.on"],speaker=NA)
scene("rc_lake_2","Step 2: after the vault fight. What to do with the vault. A major small choice; sets rc.lake.end.",S,
 "In the vault after its adepts fall, with rc.lake.on",["rc.lake.on"],"Tobin Holt",[
 ("a","Tobin Holt","There are hundreds of them. Asleep since before the city. The Cult's been taking them for years, I think. Look at the gaps in the rows.","b"),
 ("b","Tobin Holt","We can't carry them. We can't wake them. What do we do?",[
   ("Seal the shaft. Nobody takes another one.","seal",["rc.lake.end=sealed"],"good"),
   ("Tell the Scholars. They'll know what these are.","sch",["rc.lake.end=scholars"],None),
   ("The Cult pays for these. So will someone else.","sold",["rc.lake.end=sold"],"evil")]),
 ("seal","Tobin Holt","Then we drop the ladder and let the lake close over it. They can sleep. They've earned it.",None),
 ("sch","Tobin Holt","The Scholars. All right. They'll argue about it for a year, and nobody will take any while they argue.",None),
 ("sold","Tobin Holt","You're joking. You're not joking. I'll tell Mum it was the Cult that did it.",None)])
scene("rc_lake_3","Step 3: Maren, after. Three versions by rc.lake.end.",S,"Back at the huts after rc_lake_2",["rc.lake.end=sealed|rc.lake.end=scholars|rc.lake.end=sold"],M,[
 ("a",M,"He's home. He's eaten twice and told me about it four times. Thank you.",[
   ("And the holes?","h",None,None)]),
 ("h",M,"Open this morning, every one. Whatever wanted them shut has stopped wanting it. We fish.",None)])

# ======================= Ice Range chain 2: The Snow Courier =======================
S="Ice Range chain: The Snow Courier"; IL="Ilka Rusk"
scene("rc_post_1","Step 1: the courier hut below the pass. Ilka runs post over the range and her last runner did not come back. Sets rc.post.on.",S,
 "At the courier hut below the high pass, Act 2 onward",None,IL,[
 ("a",IL,"One bag, two days, over the top and down. Petrus has run it forty winters. He left three days ago.","b"),
 ("b",IL,"A Skirler flock's moved into the cornices this year. They hunt anything that walks the ridge alone.",[
   ("I'll walk it.","y",["rc.post.on"],None),("Why not wait for spring?","w",["rc.post.on"],None)]),
 ("y",IL,"Take the spare bag. If you find him, it's his round. If you don't, it's yours.",None),
 ("w",IL,"There's medicine in that bag for the far valley. Spring is a long time to have a cough.",None)])
cards("rg_post_ridge",S,"Field beat: the ridge. Skirlers dive from the ice cornices; a Thrum ring shatters a cornice onto the flock (and onto the player, if they stand under it). Fire in the dry juniper drives them off.",[
 (NA,"The ridge is a knife of snow with ice hanging off both sides in long overhangs. Something black shifts on every one of them."),
 (NA,"Ring hard up here and the whole cornice comes down. Make sure you're not under it.")],"Walking the ridge with rc.post.on",need=["rc.post.on"])
cards("rg_post_hut",S,"Field beat: the shelter halfway. Petrus, frostbitten, with the bag. The hut's door is frozen shut; fire or a heavy blow opens it.",[
 (NA,"A stone shelter halfway along the ridge, door frozen into its frame. Inside, someone has been scratching the same note on the wall for hours."),
 ("Petrus","Bag's dry. Bag's always dry. My feet are another matter.")],"Reaching the halfway shelter with rc.post.on",need=["rc.post.on"],speaker=NA)
scene("rc_post_2","Step 2: in the shelter. Petrus can't go on. One letter in the bag is from a deserter to his mother, and a Guard poster pays for news of him. Sets rc.post.end.",S,
 "In the halfway shelter, after rg_post_hut",["rc.post.on"],"Petrus",[
 ("a","Petrus","You'll take the round. Good. One thing. The fat letter on top is from the Kell boy. Ran from the Guard last spring.","b"),
 ("b","Petrus","There's a poster in the hut down there with a price on news of him. I never read the post. Forty winters. Your choice now.",[
   ("Deliver it sealed.","del",["rc.post.end=delivered"],"good"),
   ("Read it first. Then deliver it.","read",["rc.post.end=opened"],None),
   ("Take it to the Guard for the price.","sell",["rc.post.end=sold"],"evil")]),
 ("del","Petrus","Good. That's the job. The job's the only thing up here that keeps you warm.",None),
 ("read","Petrus","Then you know more than his mother does for a day. Hope it was worth it.",None),
 ("sell","Petrus","Then I'll have run my last round for nothing. Go on. Get it over with.",None)])
scene("rc_post_3","Step 3: the far valley. The mother, by rc.post.end.",S,"In the far valley after rc_post_2",["rc.post.end=delivered|rc.post.end=opened"],"Widow Kell",[
 ("a","Widow Kell","From him? Truly?","b"),
 ("b",NA,"She doesn't open it in front of you. She holds it against her chest with both hands and closes her eyes, and the cough in the next room goes on and on.","c"),
 ("c","Widow Kell","The medicine too. Sit. You'll have soup. Nobody comes over that ridge and leaves without soup.",None)])
scene("rc_post_3_sold","Step 3, the sold version: the Guard at the far valley post.",S,"In the far valley after rc_post_2 with rc.post.end=sold",["rc.post.end=sold"],"Guard clerk",[
 ("a","Guard clerk","Kell. Good. That's a name off the list. Here's your coin, and here's a receipt, and here's a pen to sign the receipt.","b"),
 ("b",NA,"Through the window you can see a woman coming up the lane with a basket, looking at every face for one she knows.",None)])

# ======================= Secret gaps: field beats =======================
S="Secret gap: The Drowned Fleet"
cards("rg_fleet_dark",S,"Twist: past the reef the water is too deep for light. Your own Volt in water would hit you as hard as anything else; frost makes one breath of air that holds for a moment.",[
 (NA,"Past the reef the water goes dark enough that you can't see your own hands. Something brushes your leg and moves on."),
 (NA,"Lightning would fill all this water, and you're in it. Cold holds a breath of air for a moment if you need it.")],
 "Diving past the reef after gap_fleet_1")
cards("rg_fleet_taken",S,"After gap.fleet.taken: the current turns and pulls toward the trench. Draw pulls the player back to a mast; otherwise swim hard for the reef.",[
 (NA,"The bell comes free, and the whole sea leans the other way. The current takes you toward the trench. Slowly at first. Then not slowly."),
 (NA,"The masts are still close. Get a hand on one.")],"Straight after gap_fleet_2 with gap.fleet.taken",need=["gap.fleet.taken"])
S="Secret gap: The Colony Road"
cards("rg_pass_cornice",S,"Twist: the paved road runs under a snow cornice. A Thrum ring or a loud fight brings it down across the road; walking quietly keeps it up.",[
 (NA,"The straight road runs under a lip of snow as long as a street. It hangs over the road like a held breath."),
 (NA,"Somewhere behind you, a bird calls once, and a little snow trickles down.")],"On the colony road after gap_pass_1")
cards("rg_pass_door",S,"Twist: the way-station door is frozen colony metal; frost makes the lock brittle for 8 s and a blow breaks it. Fire thaws it slowly.",[
 (NA,"The way-station door won't move. Frost has crept into the lock and set it like glue. Colony metal, though. Cold makes it brittle.")],
 "At the way-station door, before gap_pass_2")
cards("rg_pass_white",S,"After gap.pass.read: the edge storm past the window. Walking into the white drains health; the game turns the player round after 5 s.",[
 (NA,"You step out past the window into the white. The cold here isn't weather. It takes a little of you with every step."),
 (NA,"After a while you find yourself facing back down the road. You don't remember turning round.")],"Walking into the edge storm past the way-station",need=["gap.pass.read"])
write(["/mnt/project-files/v9-plan/scripts/ice_chains",os.path.join(HERE,"ice_chains")],"Ice Range chains and secret-gap field beats: when each plays","PLAY_WHEN.md")
