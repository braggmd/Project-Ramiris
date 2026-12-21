# Azure Expanse story layer, part 2: dialogue for the quests thread's four sea quests (game patch 0021,
# tools/gen_azure_quests.py: q_az_reef_warden, q_az_siren, q_az_behemoth, q_az_sky_whale). 2026-12-04.
# Per quest: an opening talk that sets quest.az_<q>.met (suggested new first step), a turn-in that sets
# quest.az_<q>.told (suggested new last step), and for each fight the encounter lead-in and after lines
# (qd_<enc>_in / qd_<enc>_after, played by EncounterStage). Speakers (DRAFT names, minor calls):
#   Odo, the Reefborn ferryman (already Mother Sela's helper in Guarded places) for the reef warden;
#   Hesper Coyle, Saltmouth's salvage master, for the siren and the behemoth (the lure goes back to her);
#   Nell, a Reefborn child who keeps the windwatch, for the whale road.
import os, re, sys, json
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import N, O, conv, write, BAD, no_three
HERE=os.path.dirname(os.path.abspath(__file__)); ROOT=os.path.dirname(HERE)
X=BAD+[re.compile(p,re.I) for p in [r"\bfavou?r\b",r"\bcolou?r\b",r"\bposture\b",r"\bcombo\b",r"\blamp-?bearer\b",r"\bblood\b",r"\b(north|south|east|west)",
  r"\b(temperance|chastity|diligence|kindness|charity|humility|patience)\b",r"\b(Celestial|prison|vessel|Unknown|Ramiris|Wade|regression|moons?)\b",
  r"\b[\w']+,\s+[\w']+,\s+(and\s+|or\s+)?[\w']+\b"]]
ERR=[]; L=[]; NA="Narration"
def lint(fid,t):
    try:
        for b in X: assert not b.search(t),(fid,t,b.pattern[:20])
        no_three(fid,t); assert len(t)<=170,(fid,len(t),t)
    except AssertionError as e: ERR.append(e.args)
def lines(fid,seq,last_opts=None):
    nodes=[]
    for i,(w,t) in enumerate(seq):
        lint(fid,t)
        last=i+1==len(seq)
        nodes.append(N(f"n{i}",w,t,next=None if last else f"n{i+1}",options=last_opts if last else None))
    return nodes
CLOSE={"Odo":"Good. Mind the slick rocks.","Hesper Coyle":"Then we're square. Mind the pier, it's rotten.","Nell":"Come back and tell me about it!"}
def talk(fid,q,comment,seq,when,who,need=None,sets=None,opts=None,extra=None):
    o=opts
    if sets and not opts: o=[O("I'll see to it." if "met" in sets[0] else "Goodbye.",None,set=sets)]
    if o:
        for x in o: lint(fid,x["text"]); x["goto"]="z"
        extra=(extra or [])+[N("z",who if who in CLOSE else NA,CLOSE.get(who,"You leave it there."))]
    nodes=lines(fid,seq,o)+(extra or [])
    for n in extra or []: lint(fid,n["line"])
    conv(fid,comment,"n0",nodes,"talk "+q,when,who,need=need); L.append((fid,q))
def fight(enc,q,where,who_in,ins,who_after,after):
    talk(f"qd_{enc}_in",q,f"Lead-in for {enc} ({where}).",ins,f"As {enc} starts",who_in)
    talk(f"qd_{enc}_after",q,f"After {enc}.",after,f"Once {enc} is won or spared",who_after,need=[f"encounter.{enc}.won|encounter.{enc}.spared"])

# ---- The Warden of the Reef Break (q_az_reef_warden)
talk("qd_az_reef_warden_open","q_az_reef_warden","Odo at the stilt landing: the reef boats stay in.",
 [("Odo","No boats out today. Nor yesterday. There's a warden on the reef break and it's gone wrong."),
  ("Odo","Wardens don't charge boats. This one does. Its tide lines have gone black, like ink in the water."),
  ("Odo","Go and look, if you've a strong stomach. If it's sick, the Stormcallers say water settles them. If it's past settling..."),
  ("Odo","Well. Then it's past settling.")],
 "At the Reefborn stilt landing, Act 2 on","Odo",sets=["quest.az_reef_warden.met"])
talk("qd_az_reef_warden_sick","q_az_reef_warden","Narration when the player first sees the sick warden (plays with fauna.seen.reef_warden).",
 [(NA,"The warden lifts its head out of the break. Black runs down its shell in streaks, and the water round it smells of a cellar."),
  (NA,"It sees you and bellows. The whole reef shudders.")],
 "On fauna.seen.reef_warden during the quest",NA,need=["quest.az_reef_warden.met"])
talk("qd_az_reef_warden_calmed","q_az_reef_warden","After the warden is calmed with Aqua.",
 [(NA,"The clean water washes over the shell and the black lifts off it in threads. The warden sinks low and lets out one long slow breath."),
  ("Odo","You settled it. I didn't think anyone could. Now look at the threads in the water. That's not reef muck.")],
 "Once fauna.calmed.reef_warden is set","Odo",need=["fauna.calmed.reef_warden","quest.az_reef_warden.met"])
talk("qd_az_reef_warden_killed","q_az_reef_warden","After the warden is put down.",
 [(NA,"The warden settles into the break and does not lift its head again. The black keeps leaking from its tide lines."),
  ("Odo","It was older than my grandmother's grandmother. ...Somebody did this to it. Look at the water. That's not reef muck.")],
 "Once fauna.killed.reef_warden is set","Odo",need=["fauna.killed.reef_warden","quest.az_reef_warden.met"])
fight("enc_az_reef_sludge","q_az_reef_warden","the sludge barge off the reef","Odo",
 [("Odo","There. That barge. Hooded crew tipping barrels over the side, bold as you like."),
  (NA,"A cultist looks up from the barrels and shouts. Things that were people climb out of the hold.")],
 "Odo",[("Odo","The barrels are full of the same black. They've been feeding it to the reef a barrel a night."),
  ("Odo","Help me roll the rest ashore. We'll burn them on the sand, far from the water.")])
talk("qd_az_reef_warden_turn","q_az_reef_warden","Turn-in with Odo once the sludge crew is beaten.",
 [("Odo","The boats are going out at dawn. First time in a week. Mother Sela wants your name for the net hall wall."),
  ("Odo","See more of those barrels anywhere on the coast? Tell us. We'll bring the rope.")],
 "Once enc_az_reef_sludge is won","Odo",need=["encounter.enc_az_reef_sludge.won|encounter.enc_az_reef_sludge.spared"],sets=["quest.az_reef_warden.told"])

# ---- The Song under the Hulls (q_az_siren)
talk("qd_az_siren_open","q_az_siren","Hesper Coyle on the salvage pier at Saltmouth.",
 [("Hesper Coyle","Three divers in a month. Good divers. They hear singing over the Graveyard wrecks and step off the boat smiling."),
  ("Hesper Coyle","I've got a contract on those hulls and a crew that won't go near them. Find the singer. Shut it up."),
  ("Hesper Coyle","And bring me its lure. The light. I've a buyer, and I've a grudge.")],
 "On the Saltmouth salvage pier, Act 3 on","Hesper Coyle",sets=["quest.az_siren.met"])
fight("enc_az_siren","q_az_siren","the wreck field over the Abyssal Graveyard",NA,
 [(NA,"The wrecks lie in a ring under the green water. Pale shapes drift between the masts, trailing rags."),
  (NA,"Far below, a small light swings back and forth. Then the singing starts.")],
 NA,[(NA,"The song breaks off in the middle of a note. The light at the bottom goes out, then flickers, then lies still."),
  (NA,"The lure floats up through the wreck field, still faintly warm.")])
talk("qd_az_siren_turn","q_az_siren","Turn-in with Hesper Coyle (the lure goes back).",
 [("Hesper Coyle","That's it? That's what took my divers? It's no bigger than a lantern."),
  ("Hesper Coyle","...Funny thing. It keeps pulsing. Like it's still calling something. Something a lot bigger.")],
 "Once enc_az_siren is won and the player holds siren_lure","Hesper Coyle",need=["encounter.enc_az_siren.won|encounter.enc_az_siren.spared","quest.az_siren.met"],
 opts=[O("It's yours. You paid for it.",None,set=["quest.az_siren.told"]),
       O("Keep it in a closed box. A deep one.",None,set=["quest.az_siren.told"])])

# ---- What the Lures Call (q_az_behemoth)
talk("qd_az_behemoth_open","q_az_behemoth","Hesper Coyle, after the siren: the lure is calling.",
 [("Hesper Coyle","The lure won't stop. Every night it pulses at the same hour, and every night the deep pulses back."),
  ("Hesper Coyle","The Stormcallers say there's one thing in the Graveyard that all the little lights belong to. They won't say its name."),
  ("Hesper Coyle","My buyer's withdrawn. My crew's quit. If you go down, count its bites. Everybody who came back says the same. Count.")],
 "At Saltmouth once q_az_siren is done, Act 4 on","Hesper Coyle",need=["quest.az_siren.told"],sets=["quest.az_behemoth.met"])
fight("enc_az_behemoth","q_az_behemoth","the floor of the Abyssal Graveyard",NA,
 [(NA,"The wrecks end. The floor drops away into dark that has never seen a sun."),
  (NA,"Lights hang in the black ahead. They are patient. Then the dark between them opens and keeps on opening.")],
 NA,[(NA,"The jaws close one last time and stay closed. The three lights dim, one after another, like lamps in a house going to bed."),
  (NA,"Above you, for the first time in a long time, the Graveyard is silent.")])
talk("qd_az_behemoth_turn","q_az_behemoth","Turn-in with Hesper Coyle.",
 [("Hesper Coyle","The lure's gone dark. Just stopped, an hour ago. I knew what that meant."),
  ("Hesper Coyle","The Stormcallers want to bless the Graveyard now. I told them they can bless it from the boat.")],
 "Once enc_az_behemoth is won","Hesper Coyle",need=["encounter.enc_az_behemoth.won","quest.az_behemoth.met"],sets=["quest.az_behemoth.told"])

# ---- The Whale Road (q_az_sky_whale), quiet on purpose
talk("qd_az_sky_whale_open","q_az_sky_whale","Nell on the windwatch platform.",
 [("Nell","I keep the windwatch. Well. I keep it when Gran's asleep."),
  ("Nell","On calm days the whales come over. If you've never seen one you should. Stand on the high stilts at dusk and look up."),
  ("Nell","Don't shout at it. And don't point anything sharp at it. That's the only rule.")],
 "On the Reefborn windwatch, Act 2 on","Nell",sets=["quest.az_sky_whale.met"])
talk("qd_az_sky_whale_seen","q_az_sky_whale","After the player sees a whale pass (fauna.seen.sky_whale).",
 [(NA,"It crosses the whole sky without a sound. Then the sound arrives, low enough to feel in the planks."),
  ("Nell","You saw it! Did it sing? It sang, didn't it? Gran says if it sings over you, you'll never drown.")],
 "Once fauna.seen.sky_whale is set","Nell",need=["fauna.seen.sky_whale","quest.az_sky_whale.met"],sets=["quest.az_sky_whale.told"])

for e in ERR: print("LINT",e)
assert not ERR, len(ERR)
OUTD=os.path.join(HERE,"quest_talk")
write([OUTD,"/mnt/project-files/v9-plan/scripts/quest_talk"],"Azure Expanse sea quests: when each file plays","PLAY_WHEN_azure.md")
idx={}
for fid,q in L: idx.setdefault(q,[]).append(fid)
json.dump({"draft":True,"about":"Azure Expanse sea quests (quests thread patch 0021) -> talk files. Suggested steps: a first step done on quest.az_<q>.met and a last step done on quest.az_<q>.told; qd_enc_az_* play through EncounterStage.",
           "quests":idx},open(os.path.join(OUTD,"index_batch5_azure.json"),"w"),indent=1)
print("quests",len(idx),"files",len(L))
