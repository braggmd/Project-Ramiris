# The Verdant Kin faction line in full (2026-12-03, coordinator 21:19Z: gaps list item 3). Door, Errand, Test, Oath, Turn from
# Claude/story/Outsider_faction_lines_v1_OPTION.md. The Test is Major choices row 12: with Lirael it is act3/a3_lirael_test; this file adds
# Thornwhisper's version for a player without Lirael, setting the same lirael.wound_* flags. Each step sets quest.faction_verdant_kin.<step>.
# Standing key: nomads (the outsider standing the other outsider lines use). Writes scripts/faction_kin/ (fl_kin_*). DRAFT, placeholders for Luna.
import os, sys, re
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import N, O, conv, write, no_three, BAD
HERE=os.path.dirname(os.path.abspath(__file__))
X=BAD+[re.compile(p,re.I) for p in [r"\bfavou?r\b",r"\bcolor\b",r"\bposture\b",r"\b(temperance|chastity|diligence|kindness|charity|humility|patien(ce|t)|virtue)\b"]]
def lint(w,s):
    for b in X: assert not b.search(s),(w,s)
    no_three(w,s)
NA="Narration"; TW="Elder Thornwhisper"; F="quest.faction_verdant_kin."
def scene(id,comment,sc,when,need,speaker,spec):
    nodes=[]
    for nid,who,line,nx in spec:
        lint(id,line)
        if isinstance(nx,list):
            for o in nx: lint(id,o[0])
            nodes.append(N(nid,who,line,options=[O(t,g,set=s,heart=h,standing=st) for t,g,s,h,st in nx]))
        else: nodes.append(N(nid,who,line,next=nx))
    conv(id,comment,spec[0][0],nodes,sc,when,speaker,need=need)
S="Verdant Kin line"

scene("fl_kin_door","Door: a Kin healer by the moving trees asks for water from a clean spring. Sets "+F+"door.",S,
 "Act 2 or 3, in the Verdant Veil near Ironroot Cathedral, the first time the player passes a Kin healer's camp",None,"Kin healer Wren Ashfall",[
 ("a","Kin healer Wren Ashfall","The springs on this side have gone sour. Something in the water from the city. My sick can't drink it.","b"),
 ("b","Kin healer Wren Ashfall","There's a clean one past the walking trees, if they let you through. Will you fill this for me?",[
   ("I'll bring it.","yes",[F+"door"],None,{"nomads":1}),("Not today.","no",None,None,None)]),
 ("yes","Kin healer Wren Ashfall","The trees move when you aren't looking. Look at them, then. They hate that.",None),
 ("no","Kin healer Wren Ashfall","Then I'll go myself, when my legs are better.",None)])
scene("fl_kin_door_done","Door: returning with clean water.",S,"Returning to Wren with clean spring water, after fl_kin_door",[F+"door"],"Kin healer Wren Ashfall",[
 ("a","Kin healer Wren Ashfall","Clear all the way to the bottom. You walked the trees for this.","b"),
 ("b","Kin healer Wren Ashfall","The Elder will want to see you. She doesn't want to see many people.",None)])
scene("fl_kin_errand","Errand: Thornwhisper sends seed and medicine to a village in the calcification band. Paid in medicine. Sets "+F+"errand.",S,
 "Act 3, in the canopy village, after fl_kin_door_done",[F+"door"],TW,[
 ("a",NA,"Elder Thornwhisper is very old and very small, and she sits in a chair grown from the floor of the canopy hall.","b"),
 ("b",TW,"There's a village on the Reach side where the people are turning to stone a little at a time. Seed for their fields. Medicine for the stiffness. Our runners won't go near it.","c"),
 ("c",TW,"They're afraid it catches. It doesn't. Will you carry it?",[
   ("I'll carry it.","yes",[F+"errand"],"good",{"nomads":1}),("What do I get?","pay",[F+"errand"],None,{"nomads":1})]),
 ("yes",TW,"Then you'll come back with something to tell me. I'm too old to walk there and too stubborn to stop wanting to know.",None),
 ("pay",TW,"Medicine of your own, when you bring the empty sacks back. Fair is fair.",None)])
scene("fl_kin_errand_village","Errand: the calcifying village. One quiet scene.",S,"Arriving at the calcification-band village with the Kin's sacks, after fl_kin_errand",[F+"errand"],"Villager",[
 ("a",NA,"A village on the edge of the Reach where every door stands open. The people move slowly. White stone shows at their knuckles and the backs of their necks.","b"),
 ("b","Villager","Seed? From the Kin? We'll plant it this week. Whoever's still bending by then.",None)])
scene("fl_kin_test","Test, without Lirael: Thornwhisper asks the Wound question (Major choices row 12). Same flags as a3_lirael_test.",S,
 "Act 3, in the canopy village after fl_kin_errand_village, if Lirael is not recruited (a3_lirael_test plays instead when she is)",[F+"errand","!companion.lirael.recruited"],TW,[
 ("a",TW,"The Wound on our east edge grows a stride a day. Healing it takes weeks. Fire takes an afternoon.","b"),
 ("b",TW,"Some of my people still live in the grove beside it. They won't leave for me. They might leave for you.",[
   ("We heal it slowly.","heal",["lirael.wound_healed",F+"test"],"good",{"nomads":1}),
   ("Warn them out, then burn it.","warn",["lirael.wound_burned",F+"test"],None,None),
   ("Burn it now.","burn",["lirael.wound_burned","lirael.grove_burned_inside",F+"test"],"evil",{"nomads":-3})]),
 ("heal",TW,"Weeks, then. Growing takes time. So does this. I'm glad somebody young said it.",None),
 ("warn",NA,"It takes a day to walk them out, tree by tree, arguing. Then the Elder lets you light it, and watches until it's done.",None),
 ("burn",NA,"The grove goes up with the Wound. Some of them get out. The Elder doesn't speak to you again, and none of the Kin will meet your eye.",None)])
scene("fl_kin_oath","Oath: the Verdant Heart. The Kin show the player what Focusing was meant to be. Sets "+F+"oath.",S,
 "Act 3, after fl_kin_test or a3_lirael_test, if not lirael.grove_burned_inside",[F+"errand","!lirael.grove_burned_inside"],TW,[
 ("a",NA,"Under the canopy village, a hollow in the roots of the oldest tree, and in it a slow green light that beats about once a season.","b"),
 ("b",TW,"The Verdant Heart. Your powers pull. You've noticed. Focusing was never meant to pull. It was meant to ask.","c"),
 ("c",NA,"She puts your hand on the root. For a long moment the green light gives you nothing at all. Then, because you waited, it gives you a little.","d"),
 ("d",TW,"That's the whole lesson. The Kin will stand with you if you'll stand with that.",[
   ("I'll stand with it.","yes",[F+"oath"],None,{"nomads":2}),("Not yet.","no",None,None,None)]),
 ("yes",TW,"Then you're Kin, as far as the trees are concerned. They'll stop moving out of your way to spite you.",None),
 ("no",TW,"Not yet is a fine answer. The old tree beats slower than you do.",None)])
scene("fl_kin_turn","Turn: Act 4, the infection reaches the Veil's edge. Hold the edge while the Kin move their sick. No Heart tag. Sets "+F+"turn.",S,
 "Act 4, at the Veil's edge when the dark districts begin, if "+F+"oath",[F+"oath"],TW,[
 ("a",NA,"Grey creeps out of the Wound in long fingers. Behind you, the Kin are carrying their sick down the root stair, two to a stretcher, slowly.","b"),
 ("b",TW,"They need until dusk. Hold the edge till then. Fire burns the grey back and the green won't catch. You know that already.","c"),
 ("c",TW,"Go on. I'll be on the stair counting stretchers. I'm good at counting.",[("Hold the edge.","hold",[F+"turn"],None,{"nomads":1})]),
 ("hold",NA,"You hold it. At dusk the last stretcher goes down the stair, and the Elder, last of all, walks down after it on her own feet.",None)])
write(["/mnt/project-files/v9-plan/scripts/faction_kin",os.path.join(HERE,"faction_kin")],"The Verdant Kin line: when each plays","PLAY_WHEN.md")
