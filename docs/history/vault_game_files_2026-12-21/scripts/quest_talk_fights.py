# Side quest dialogue, batch 3a: fight lines for the Act 1 and 2 outskirts quests (region quests and their small
# requests) whose dialogue was written before their fights existed. 2026-12-04, coordinator relay 01:28Z.
# One pair per encounter, named by the encounter so the encounter staging can play them without a lookup:
#   qd_<enc>_in     plays as the encounter starts (the lead-in: who is there, what is at stake). Short, it never blocks.
#   qd_<enc>_after  plays once encounter.<enc>.won (or .spared) is set, before the quest's next scene.
# The region chains (rc_*) already carry their fight lines (region_field/rg_*), and the priest Stands have their barks
# (big_fights), so they are not here. Sources: the quests in scripts/quests/, code/quests/encounters_index.json.
import os, re, sys, json
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import N, O, conv, write, BAD, no_three
HERE=os.path.dirname(os.path.abspath(__file__)); ROOT=os.path.dirname(HERE)
X=BAD+[re.compile(p,re.I) for p in [r"\bfavou?r\b",r"\bcolou?r\b",r"\bposture\b",r"\bcombo\b",r"\blamp-?bearer\b",r"\bblood\b",
  r"\b(temperance|chastity|diligence|kindness|charity|humility|patience)\b",r"\b(Celestial|prison|vessel|Unknown|Ramiris|Wade|regression)\b",
  r"\b[\w']+,\s+[\w']+,\s+(and\s+|or\s+)?[\w']+\b"]]
ERR=[]; L=[]; NA="Narration"
def pair(enc,q,where,who_in,ins,who_after,after):
    for fid,who,lines,when,need in ((f"qd_{enc}_in",who_in,ins,f"As {enc} starts ({where})",None),
                                     (f"qd_{enc}_after",who_after,after,f"Once {enc} is won or spared",[f"encounter.{enc}.won|encounter.{enc}.spared"])):
        nodes=[]
        for i,(w,t) in enumerate(lines):
            try:
                for b in X: assert not b.search(t),(fid,t,b.pattern[:20])
                no_three(fid,t); assert len(t)<=170,(fid,len(t),t)
            except AssertionError as e: ERR.append(e.args)
            nodes.append(N(f"n{i}",w,t,next=f"n{i+1}" if i+1<len(lines) else None))
        conv(fid,f"Fight line for {q} ({enc}).","n0",nodes,"fight "+enc,when,who,need=need); L.append((fid,q,enc,when))

# ---- small requests (the fight comes first; the quest's own scene follows the after line) ----
pair("enc_sq_rq_crowns_kids","q_rq_crowns_kids","the observatory path, Verdant Crowns",NA,
 [(NA,"High on the observatory steps, three small faces. Below them, on the path, grey wolves pace and sniff the wind."),
  ("Scholar child","Don't come up! They follow whoever comes up!")],
 "Scholar child",[("Scholar child","Are they gone? Really gone? ...Can we come down now? We can't, actually. That's the other problem.")])
pair("enc_sq_rq_crowns_quarry","q_rq_crowns_quarry","the quarry floor, Verdant Crowns","Quarry foreman",
 [("Quarry foreman","The fall broke open a den! Things are coming out of the rock. Keep them off us, we'll keep digging!")],
 "Quarry foreman",[("Quarry foreman","That's the last of them. Now. He's still swearing under there. Good sign.")])
pair("enc_sq_rq_groves_blight","q_rq_groves_blight","the grey ring, Whispering Groves","Grove Warden",
 [("Grove Warden","Something guards the middle. It came up out of the grey when we tried to dig."),
  (NA,"The ground in the ring is soft and black. Something under it is moving toward you.")],
 "Grove Warden",[("Grove Warden","There. Now dig, while the ground is quiet. Use a spade. Don't touch it with your hands.")])
pair("enc_sq_rq_reach_birds","q_rq_reach_birds","the lightning tree, Endless Reach","Clan child",
 [("Clan child","Skirlers! They want the eggs! The storm's not done yet!"),
  (NA,"Thunder rolls over the plain. The Thunderbird screams from the nest, wings spread over its eggs.")],
 "Clan child",[("Clan child","The storm's breaking. They've gone. She's still sitting. She's still sitting!")])
pair("enc_sq_rq_reach_deserter","q_rq_reach_deserter","the Clan farm, Endless Reach",NA,
 [(NA,"Three riders in old Guard coats come up the farm track with a warrant and a rope."),
  ("Bounty man","Deserter's in that house. Step aside. The bounty's not split four ways.")],
 "Deserter",[("Deserter","You turned them. Why would you... no. Don't tell me why. Come inside. We should talk.")])
pair("enc_sq_rq_sea_whale","q_rq_sea_whale","the sandbar, Azure Shallows","Stormcaller",
 [(NA,"The sky-whale lies on the sandbar, breathing slow. In the shallows round it, Brinejaws circle, waiting for it to weaken."),
  ("Stormcaller","The tide turns soon. Keep them off till it does.")],
 "Stormcaller",[("Stormcaller","The water's rising. They won't come back while it's deep. Now, about floating her...")])

# ---- region quests (the fight sits between two scenes) ----
pair("enc_sq_region_crowns","q_region_crowns","the survey line, Verdant Crowns","Mattis Glen",
 [("Mattis Glen","Seven lights in a line, and somebody's guarding the line. Of course they are."),
  (NA,"Hooded figures stand at the first censer. They have seen the two of you and they are not going to let you read their map.")],
 "Mattis Glen",[("Mattis Glen","They burned their own notes. Not all of them. The quarry office will have the rest. Pitch is bought somewhere.")])
pair("enc_sq_region_groves","q_region_groves","the chime road, Whispering Groves","Sorrel",
 [("Sorrel","Listen. The chime's moving toward the lakes. And something's following it, the same as us."),
  (NA,"Between the ringing trees, grey wolves slip from shadow to shadow.")],
 "Sorrel",[("Sorrel","They were after the Shards too, or after whoever carried them. Take these to the Matron. She'll know what they're worth.")])
pair("enc_sq_region_ice","q_region_ice","the Skirler roost, Ice Range","Old Brannoch",
 [("Old Brannoch","That cliff. That's where they roost. Strung up there like lamps, by somebody who wanted a toll road nobody uses."),
  (NA,"The cliff face shrieks. A flock tears loose from it and comes down the wind.")],
 "Old Brannoch",[("Old Brannoch","Quiet. First quiet in a year. The cutters can go home. Now there's the matter of what they owe me.")])
pair("enc_sq_region_reach","q_region_reach","the bull's grass, Endless Reach",NA,
 [(NA,"The trail ends where the caravan did. Pack Hunters are still picking at the wreck. They lift their heads and start to giggle."),
  (NA,"Beyond them, the herd bull stamps and bellows in a cloud of wrong smoke.")],
 NA,[(NA,"The wreck is quiet. The bull has run off toward the Crown, and the storm is coming in behind it.")])
pair("enc_sq_region_sea","q_region_sea","the chapel cave, Azure Shallows","Maren Shoal",
 [("Maren Shoal","Tide's turning. We've got till the water's at the chapel door. And we're not the only ones who came for the bell."),
  (NA,"Shapes slide through the flooded nave. The bell above them hums, though nobody has touched it.")],
 "Maren Shoal",[("Maren Shoal","We made it, just. Listen to it hum. Something out in the deep heard that too.")])

# ---- Acts 3 to 5 (batch 4): companion personal quests, the Veil, the Peaks, the Veiled Flame ----
pair("enc_pq_saiya","q_comp_saiya_hummer","the tank room, with Saiya","Saiya",
 [("Saiya","Boots on the stair. They know he talked to me. They'll shut him up the way they shut everyone up."),
  ("Saiya","Keep him breathing. I haven't decided what I want from him yet.")],
 "Saiya",[("Saiya","He's alive. He's shaking. ...Good. Let him shake. I want him awake for this.")])
pair("enc_pq_rhen","q_comp_rhen_riders_road","the riders' last camp at the Hem, with Rhen","Rhen Windmane",
 [(NA,"Pack Hunters nose through the old tent poles, giggling at the bones under the snow."),
  ("Rhen Windmane","Not here. They don't get to sit at this fire. Ride them off!")],
 "Rhen Windmane",[("Rhen Windmane","Gone. They were in her camp, nosing at the poles. ...Help me look at the names.")])
pair("enc_pq_lirael","q_comp_lirael_four","the Mender's cache, with Lirael","Lirael Mossvein",
 [(NA,"The cache is a cold room of shelves and glass. Something wet and many-legged has nested in the black sludge on the floor."),
  ("Lirael Mossvein","The cure's on the top shelf. Don't let it touch the jars. Don't let it touch you.")],
 "Lirael Mossvein",[("Lirael Mossvein","The jars are whole. Four children, four jars. Let's go before I start crying in his room.")])
pair("enc_sq_region_veil","q_region_veil","the Kin's camp, Verdant Veil","Bryn",
 [(NA,"The swarm comes up out of the grey scar. Binders cling to the pipe, and smaller things crawl into the coughing camp."),
  ("Bryn","They're in the houses! Gran's in there!")],
 "Bryn",[("Bryn","They're gone. Gran's coughing, but she's swearing too. Swearing's good. Swearing means better.")])
pair("enc_sq_rf_earn","q_rf_earn","the Warren's errand, Frostshatter Peaks","Tobin Havel",
 [("Tobin Havel","The high run's never empty. Whatever you're carrying for us, something up there wants it more.")],
 "Tobin Havel",[("Tobin Havel","You came back down with it. Grandmother will want to see your hands. That's how she says thank you.")])
pair("enc_sq_rq_peaks_anchor","q_rq_peaks_anchor","the anchor stone, Frostshatter Peaks","Warrenkin singer",
 [(NA,"The crack in the anchor stone whines. Out of the storm beyond it, things with too many joints climb toward the sound."),
  ("Warrenkin singer","They come every night the song is weak. Keep them off the stone while we mend it.")],
 "Warrenkin singer",[("Warrenkin singer","The crack's filled. Listen. Hardly a whine. Now, the song. It's the song that keeps it.")])
pair("enc_sq_rq_peaks_runner","q_rq_peaks_runner","the high road down, Frostshatter Peaks","Warrenkin youth",
 [(NA,"Halfway down the high road, shapes cross the path ahead. They've smelt the youth, and they don't care about you."),
  ("Warrenkin youth","Should I run? I'm fast. I'm very fast.")],
 "Warrenkin youth",[("Warrenkin youth","You didn't let me run. ...Thank you. Is it much further? Is the city loud?")])
pair("enc_sq_faction_veiled_flame","q_faction_veiled_flame","the cultist's hideout, for the Veiled Flame","Veiled knight",
 [("Veiled knight","He's in the cellar with three of his own. They'll fight. He won't. He's not the fighting sort."),
  (NA,"Below, a hooded man drops his knife and puts his hands on his head before anyone has moved.")],
 "Veiled knight",[("Veiled knight","That's his guard done. And him on his knees. Now comes the part the Flame is for.")])

for e in ERR: print("LINT",e)
assert not ERR
OUTD=os.path.join(HERE,"quest_talk")
write([OUTD,"/mnt/project-files/v9-plan/scripts/quest_talk"],"Fight lines for the side, companion and outskirts quests (batches 3a and 4): when each file plays","PLAY_WHEN_fights.md")
idx={}
for fid,q,enc,when in L: idx.setdefault(q,[]).append(fid)
json.dump({"draft":True,"about":"Quest id -> fight lead-in and after files, named qd_<enc>_in and qd_<enc>_after.","quests":idx},open(os.path.join(OUTD,"index_batch3a.json"),"w"),indent=1)
print("quests",len(idx),"files",len(L))
