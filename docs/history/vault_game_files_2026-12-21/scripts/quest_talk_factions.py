# Side quest dialogue, batch 2: the seven faction lines that open in Acts 1 and 2 (King's Guard, Great Houses, Scholars of
# Inkward, Underground Syndicates, Windborne Clans, Grove Wardens, the sea groups). 2026-12-04, coordinator relay 01:28Z.
# Each line has five steps (Door, Errand, Test, Oath, Turn) and one fight step. The faction_lines/fl_*.json files already
# carry some beats; quests.py bridges those steps to their flags (FL_BRIDGE below, read by quests.py). This file writes the
# missing beats, each setting quest.faction_<id>.<step>. A beat after a fight waits for encounter.<enc>.won or .spared.
# Sources: story/Faction_story_lines_v1_OPTION.md, story/Outsider_faction_lines_v1_OPTION.md, code/quests/encounters_index.json.
import os, re, sys, json
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import N, O, conv, write, BAD, no_three
HERE=os.path.dirname(os.path.abspath(__file__)); ROOT=os.path.dirname(HERE)
X=BAD+[re.compile(p,re.I) for p in [r"\bfavou?r\b",r"\bcolou?r\b",r"\bposture\b",r"\bcombo\b",r"\blamp-?bearer\b",r"\bblood\b",
  r"\b(temperance|chastity|diligence|kindness|charity|humility|patience)\b",r"\b(Celestial|prison|vessel|Unknown|Ramiris|Wade|regression)\b",
  r"\b[\w']+,\s+[\w']+,\s+(and\s+|or\s+)?[\w']+\b"]]
ERR=[]; L=[]
NA="Narration"
ENC=lambda f: f"encounter.enc_sq_faction_{f}.won|encounter.enc_sq_faction_{f}.spared"
def F(fid,fac,step,comment,nodes,when,speaker,need=None):
    for n in nodes:
        for t in [n["line"]]+[o["text"] for o in n.get("options",[])]:
            try:
                for b in X: assert not b.search(t),(fid,t,b.pattern[:20])
                no_three(fid,t); assert len(t)<=170,(fid,len(t),t)
            except AssertionError as e: ERR.append(e.args)
    conv(fid,comment,nodes[0]["id"],nodes,"faction line "+fac,when,speaker,need=need); L.append((fid,fac,step,when))
def S(f,*st): return [f"quest.faction_{f}.{s}" for s in st]
# Steps an existing faction_lines file already covers: quests.py reads these as "either" checks.
FL_BRIDGE={
 "guard":{"door":"fl_guard.door","test":"fl_guard.fence_honest|fl_guard.fence_framed"},
 "houses":{"door":"fl_houses.door","test":"quest.sq_crown_credit.finish","turn":"fl_houses.kept_own|fl_houses.spent_on_poor"},
 "scholars":{"door":"fl_scholars.door","turn":"fl_scholars.fragment_burned|fl_scholars.fragment_kept"},
 "syndicates":{"door":"fl_syndicate.door"},
 "sea_groups":{"test":"fl_sea.truce|fl_sea.sold_out"},
 "windborne":{"turn":"ws.fl_windborne.run=camps|ws.fl_windborne.run=farms|ws.fl_windborne.run=danger|ws.fl_windborne.run=sold"},
 "grove_wardens":{"turn":"fl_grove.shards_city|fl_grove.shards_hidden|fl_grove.shards_sold"},
 # the Veiled Flame (Acts 3 to 4): every beat is in veiled_flame/ and faction_lines/ already; the turn is the Crown path only
 "veiled_flame":{"door":"veiled_flame.test_on","errand":"veiled_flame.test_passed","test":"fl_flame.refused|fl_flame.killed","turn":"ws.leader=crown"}}

# ================= King's Guard =================
f="guard"; A="Aldric Sterling"
F("qd_fac_guard_errand",f,"errand","Act 2. Escort a caravan the Beasts will hit. Ends on the fight lead-in (enc_sq_faction_guard).",[
 N("a",A,"Grain caravan to the lake farms. Six wagons, four guards, one of you. The road's been quiet. I don't like quiet.",options=[O("I'll walk with it.","b")]),
 N("b",NA,"Two miles out, the draught animals stop and won't be whipped on. In the ditch beside the road, something is laughing.",options=[O("Keep the wagons moving.","c",set=S(f,"errand"))]),
 N("c",A,"Wheels turning, heads down! Nobody stops for anything!")],
 "Once fl_guard.door is set, at the Citadel gate","Aldric Sterling",need=["fl_guard.door"])
F("qd_fac_guard_oath",f,"oath","Act 2 to 3. Sworn at the Muster Stair; the contract knives. After the caravan fight and the fence test.",[
 N("a",A,"The Muster Stair. Every Guard who ever served climbed it once to swear and once to be carried down.",next="b"),
 N("b",A,"You brought the caravan in. You brought the fence in. Take the knife. Cut your name into the roll.",options=[
   O("Cut it.","c",set=S(f,"oath"),standing={"guard":2}),
   O("I'll serve without the knife.","d",set=S(f,"oath"),standing={"guard":1})]),
 N("c",A,"Welcome to the Guard. The pay is bad. The company is worse. You'll never be alone on a wall again."),
 N("d",A,"Hm. Some of the best never swore. Your name goes on the roll anyway. In my hand.")],
 "After the caravan is through and the fence test is done","Aldric Sterling",need=[ENC(f),"fl_guard.fence_honest|fl_guard.fence_framed"])
F("qd_fac_guard_turn",f,"turn","Act 4. The Guard holds the districts during the Clock. A Warden player commands one district's defense.",[
 N("a",A,"The districts are going dark one by one. I can hold four. There are seven.",next="b"),
 N("b",A,"You'll take one. Pick it, and hold it till the bells say otherwise.",options=[
   O("The lower city. Warrenrow.","c",set=S(f,"turn")+["fl_guard.held=warrenrow"],road="lantern"),
   O("The Veinworks. Without power, the rest fall.","d",set=S(f,"turn")+["fl_guard.held=veinworks"],road="iron")]),
 N("c",A,"The poorest street in the city, and you chose it first. Go."),
 N("d",A,"Cold sense. Correct, too. Go.")],
 "Act 4, once the Guard oath is sworn","Aldric Sterling",need=S(f,"oath")+["act4.districts_dark"])

# ================= Great Houses =================
f="houses"; H="House steward"
F("qd_fac_houses_errand",f,"errand","Act 2. Fund the Windborne for the Spine gate assault, on House credit.",[
 N("a",H,"The Windborne will ride for the Spine gate if somebody pays for the oats. The House will pay. Through you.",next="b"),
 N("b",H,"Take this note to the Clan quartermaster. Don't haggle. The House doesn't haggle, it remembers.",options=[
   O("Deliver it as written.","c",set=S(f,"errand")),
   O("Add a line: the House pays for their wounded too.","d",set=S(f,"errand")+["fl_houses.paid_wounded"],road="lantern")]),
 N("c",H,"Good. The riders will be told who fed their horses."),
 N("d",H,"...That will cost us. It will also be very difficult to take back. Fine.")],
 "Once fl_houses.door is set, at the House counting desk","House steward",need=["fl_houses.door"])
F("qd_fac_houses_oath",f,"oath","Act 3. Sworn as a Factor with a House seal. A rival House demands a yard duel first (enc_sq_faction_houses).",[
 N("a",H,"The seal is ready. And a rival House says you've no right to it. They've named a champion.",next="b"),
 N("b",H,"It's an old custom. A yard, a crowd, two blades. Nobody dies, usually. Stand for us?",options=[O("I'll stand.","c",set=S(f,"oath"))]),
 N("c",NA,"The crowd parts. In the yard, the rival champion is already stretching.")],
 "After the credit war (sq_crown_credit) is finished","House steward",need=["quest.sq_crown_credit.finish"])
F("qd_fac_houses_seal",f,"oath","Act 3. The seal, after the yard duel.",[
 N("a",H,"Our champion. They'll be talking about that in every counting room by supper.",next="b"),
 N("b",NA,"The seal is heavy, warm from the steward's hand. A House sigil in old gold.",options=[
   O("Take it.","c",standing={"court":2}),O("Take it, and ask what it costs.","d",standing={"court":1})]),
 N("c",H,"Factor. Spend it wisely. Spend it, at least."),
 N("d",H,"It costs your name, whenever the House needs to borrow it. Everything costs that, here.")],
 "After the yard duel is won","House steward",need=S(f,"oath")+[ENC(f)])

# ================= Scholars of Inkward =================
f="scholars"; SC_="Scholar"
F("qd_fac_scholars_errand",f,"errand","Act 2. Recover a fragment from a sealed vault (enc_sq_faction_scholars).",[
 N("a",SC_,"There's a vault under the old stacks we stopped opening sixty years ago. The fragment we need is in it. So is whatever we locked in with it.",options=[O("I'll bring it out.","b")]),
 N("b",NA,"The vault is cold. The fragment lies on a reading stand. The dust around it has footprints in it, and they aren't yours.",options=[O("Take the fragment.","c",set=S(f,"errand"))]),
 N("c",NA,"Something in the dark of the vault turns to look at the light.")],
 "Once fl_scholars.door is set, at the old stacks","Scholar",need=["fl_scholars.door"])
F("qd_fac_scholars_test",f,"test","Act 2 to 3. Read the First King Scrap aloud in the archive.",[
 N("a",SC_,"You got it out. Now the hard part. Read it. Aloud. In front of the masters, who all claim they can read it and none of whom can.",next="b"),
 N("b",NA,"The scrap is in the King's script. The words come easily, the way they did for the copyist.",options=[O("Read it aloud.","c",set=S(f,"test"))]),
 N("c",NA,"'What is sealed must be paid for. Each time. By someone.' The archive goes very quiet.",next="d"),
 N("d",SC_,"Well. That's the end of a few careers. Yours is just starting.")],
 "After the vault fight","Scholar",need=S(f,"errand")+[ENC(f)])
F("qd_fac_scholars_oath",f,"oath","Act 3. Sworn as a Reader; access to the deep stacks. (Not the priest: the Scholars' rank of the same name.)",[
 N("a",SC_,"The masters voted. Narrowly, and with shouting. You're to be a Reader of the archive.",options=[
   O("Accept the key to the deep stacks.","b",set=S(f,"oath")),
   O("Ask what the deep stacks hold.","c",set=S(f,"oath"))]),
 N("b",SC_,"Lock the door behind you. Always. Things in there wander."),
 N("c",SC_,"Everything we were afraid to read. Now you're the one who isn't.")],
 "After the reading","Scholar",need=S(f,"test"))

# ================= Underground Syndicates =================
f="syndicates"; P="Pickpocket"
F("qd_fac_synd_errand",f,"errand","Act 1 to 2. Fence a trophy, and learn it is a Thrall horn.",[
 N("a",P,"Easy job. Take this to the Dustveil fence, get the price, bring the coin. Don't open the cloth.",options=[O("Open the cloth.","b"),O("Carry it as it is.","c")]),
 N("b",NA,"A curved grey horn, cracked and sawn off something that was once an animal. It smells of the goo the Thralls leave behind.",next="c"),
 N("c",NA,"The fence weighs it and pays double, then chalks a crook on the cloth and sets it aside for 'the regular buyer'.",options=[O("Take the coin back.","d",set=S(f,"errand"))]),
 N("d",P,"Double? For a horn? ...Somebody wants those very badly. I don't like that.")],
 "Once fl_syndicate.door is set, in Dustveil","Pickpocket",need=["fl_syndicate.door"])
F("qd_fac_synd_heist",f,"test","Act 2. The first heist: a House vault. Opens the Tappers line. Ends on the escape fight (enc_sq_faction_syndicates).",[
 N("a",P,"House vault. Two locks, one guard who sleeps, one who doesn't. We go in at the bell.",options=[O("Go in.","b")]),
 N("b",NA,"Inside: crates of sealed lamp-credit chits. More light than Dustveil sees in a year.",options=[O("Fill the bags.","c",set=S(f,"test"))]),
 N("c",P,"Bells! Who rang the... the one who doesn't sleep. Out! Now!")],
 "After the trophy errand","Pickpocket",need=S(f,"errand"))
F("qd_fac_synd_oath",f,"oath","Act 2 to 3. Sworn in a Dustveil cellar. A safe house and a name only the Syndicate uses.",[
 N("a",NA,"A cellar under a cooper's. Candles, a table, six people who don't give names.",next="b"),
 N("b",P,"You got out with the take. That's the oath, mostly. The rest is a name. Pick one. Nobody up there will ever hear it.",options=[
   O("Call me Lark.","c",set=S(f,"oath")+["fl_syndicate.name=lark"],standing={"undercroft":2}),
   O("Call me Nobody.","d",set=S(f,"oath")+["fl_syndicate.name=nobody"],standing={"undercroft":2})]),
 N("c",P,"Lark. Up early, sings when it shouldn't. Fits."),
 N("d",P,"Ha. Nobody. Everyone tries that one. You're the first it suits.")],
 "After the escape from the House vault","Pickpocket",need=S(f,"test")+[ENC(f)])
F("qd_fac_synd_turn",f,"turn","Act 4. The Syndicate moves people out through the smugglers' routes while the districts go dark.",[
 N("a",P,"Smugglers' runs go under three districts. We usually move crates. Tonight we move people, as many as fit.",options=[
   O("Move them free. I'll pay what's owed.","b",set=S(f,"turn")+["fl_syndicate.routes=free"],road="lantern"),
   O("Charge the rich. Carry the poor.","c",set=S(f,"turn")+["fl_syndicate.routes=fair"],road="iron")]),
 N("b",P,"Free. The crews will grumble the whole way, and then tell their children they did it."),
 N("c",P,"Now that's Syndicate thinking. Rich pay double, poor ride free.")],
 "Act 4, once the Syndicate oath is sworn","Pickpocket",need=S(f,"oath")+["act4.districts_dark"])

# ================= Windborne Clans =================
f="windborne"; K="Khaness Stormrider"; R="Wounded rider"
F("qd_fac_wind_door",f,"door","Act 2. A wounded rider on the road (an AI director nudge). Bring them to a Clan camp, or take their beast.",[
 N("a",R,"Pack Hunters. Took my leg and half my herd. My mount's still good. She'll carry one.",options=[
   O("Then she carries you. To your camp.","b",set=S(f,"door")+["fl_windborne.rider_saved"],road="lantern",standing={"nomads":1}),
   O("Then she carries me. You'll keep.","c",set=S(f,"door")+["fl_windborne.mount_taken"],road="iron")]),
 N("b",NA,"At the camp, they take the rider down gently. A woman in a storm-grey coat watches you the whole time."),
 N("c",R,"...Riders don't forget faces. Neither do their horses.")],
 "Act 2, on the outer roads, seeded by the AI director","Wounded rider")
F("qd_fac_wind_errand",f,"errand","Act 2. Recover a herd scattered by a Pack Hunter run (enc_sq_faction_windborne). The Clans pay in a riding beast.",[
 N("a",K,"You brought my rider home. Now my herd's spread over three valleys and the things that did it are still out there.",options=[O("I'll bring them in.","b",set=S(f,"errand"))]),
 N("b",K,"Ride low. Don't call to the herd. The Hunters hear names.")],
 "After the wounded rider is brought to camp","Khaness Stormrider",need=["fl_windborne.rider_saved"])
F("qd_fac_wind_test",f,"test","Act 3. The herd-rights test without Rhen (with Rhen it is his arc's scene; Major choices row 10).",[
 N("a",K,"Rhen should be asking this. He isn't here. So I will. Who rides the herd's grazing? The clan that holds it, or the clan that needs it?",options=[
   O("The clan that needs it.","b",set=S(f,"test")+["fl_windborne.rights=need"],road="lantern"),
   O("The clan that holds it.","c",set=S(f,"test")+["fl_windborne.rights=hold"],road="iron")]),
 N("b",K,"Need. That answer has started wars. It's also ended them."),
 N("c",K,"Hold. Old law. It keeps peace until winter.")],
 "After the herd is brought in, if Rhen is not with the player","Khaness Stormrider",need=[ENC(f),"!companion.rhen.recruited"])
F("qd_fac_wind_oath",f,"oath","Act 3. Ride with the Clans at the Spine gate, then the Sky Sentinel ridge.",[
 N("a",K,"We ride for the Spine gate at first light. After, the Sky Sentinel ridge. Ride with us, and you're Clan.",options=[O("I'll ride.","b",set=S(f,"oath"),standing={"nomads":2})]),
 N("b",K,"Then take the mount we owe you. She's fast and she bites. You'll suit each other.")],
 "After the herd-rights test (or Rhen's version of it)","Khaness Stormrider",need=["quest.faction_windborne.test|companion.rhen.herd_rights"])

# ================= Grove Wardens =================
f="grove_wardens"; M="Matron Silverwhisper"; GW="Grove Warden"
F("qd_fac_grove_door",f,"door","Act 2. A grove road blocked by blight. Clear it, and a Warden thanks you with a seed.",[
 N("a",NA,"The grove road is choked with grey growth that crawls over the stones like wet ash. It flinches from your hand.",options=[O("Clear it.","b",set=S(f,"door"))]),
 N("b",GW,"You cleared it bare-handed. Most people bring fire and burn the road with it. Take this seed. Plant it somewhere you'll come back to.")],
 "Act 2, on the grove road","Grove Warden")
F("qd_fac_grove_errand",f,"errand","Act 2 to 3. Guard a Shard-carrier from the Reader's thieves (enc_sq_faction_grove_wardens).",[
 N("a",M,"One of my carriers walks a Shard to the Whispering Shrine tonight. The Reader's people know it. Walk with her.",options=[O("I'll walk with her.","b",set=S(f,"errand"))]),
 N("b",NA,"Halfway along the grove road, ink-cuffed men step out of the trees with knives.")],
 "Once the grove road is cleared","Matron Silverwhisper",need=S(f,"door"))
F("qd_fac_grove_test",f,"test","Act 3. Without Kaelin, the Matron asks the player to keep a Shard safe overnight while it plays (Major choices row 11 is Kaelin's).",[
 N("a",M,"Kaelin would know what to do with this. She isn't here. So you'll keep it. One night. Don't let it out of your hand.",next="b"),
 N("b",NA,"At midnight the Shard grows warm and starts to whisper in a voice you almost know. It shows you a hall full of light, and a man with a crown, weeping.",options=[
   O("Hold it till morning.","c",set=S(f,"test")),O("Cover it. Don't listen.","d",set=S(f,"test"))]),
 N("c",M,"You listened all night. Good. Now you know what we're keeping."),
 N("d",M,"Covered, and still whole. That's also a kind of keeping.")],
 "After the Shard-carrier is through, if Kaelin is not with the player","Matron Silverwhisper",need=[ENC(f),"!companion.kaelin.recruited"])
F("qd_fac_grove_oath",f,"oath","Act 3. The Shards rebuilt into the First King's memory, heard in the Whispering Shrine.",[
 N("a",NA,"The Shards sit in a ring on the shrine floor. When the last one is set they speak together. The shrine fills with one man's memory.",next="b"),
 N("b",M,"The Wardens have kept this for a long time. Now you've heard it too. That makes you one of us, whether you swear or not.",options=[O("Then I'm one of you.","c",set=S(f,"oath"))]),
 N("c",M,"Then keep the seed we gave you. It's the only oath we have.")],
 "After the Shard test (or Kaelin's version of it)","Matron Silverwhisper",need=["quest.faction_grove_wardens.test|companion.kaelin.shard_test"])

# ================= The sea groups =================
f="sea_groups"; D="Reefborn diver"
F("qd_fac_sea_door",f,"door","Act 2. A wreck on the shore: Reefborn salvage it, the Legion raid it, the Stormcallers bless the dead.",[
 N("a",NA,"A merchant hull lies broken on the rocks. Divers swim it from below. Armed men wait on the cliff. A robed woman sings over the drowned.",options=[
   O("Help the divers.","b",set=S(f,"door")+["fl_sea.first=reefborn"]),
   O("Help the singer bury the dead.","c",set=S(f,"door")+["fl_sea.first=stormcallers"])]),
 N("b",D,"Extra pair of lungs. Good. Grab what floats. Leave what's dead."),
 N("c",NA,"The singer nods to you and goes on. The men on the cliff look disappointed.")],
 "Act 2, on the shore below the Shallows","Narration")
F("qd_fac_sea_errand",f,"errand","Act 2 to 3. Clear a sunken vault of the Cult's sludge (enc_sq_faction_sea_groups).",[
 N("a",D,"There's an old vault under the bay, and something's been pouring black sludge into it. The fish won't go near. Neither will we, alone.",options=[O("I'll go down with you.","b",set=S(f,"errand"))]),
 N("b",NA,"Under the water the vault door hangs open. Inside, the sludge moves like it's breathing, and things in it are waking up.")],
 "After the wreck","Reefborn diver",need=S(f,"door"))
F("qd_fac_sea_oath",f,"oath","Act 3. Sworn to one group: a boat and a sea route.",[
 N("a",D,"After the truce, or whatever it was, the groups want to know whose you are.",options=[
   O("The Reefborn.","b",set=S(f,"oath")+["fl_sea.sworn=reefborn"]),
   O("The Stormcallers.","c",set=S(f,"oath")+["fl_sea.sworn=stormcallers"]),
   O("The Legion.","d",set=S(f,"oath")+["fl_sea.sworn=legion"])]),
 N("b",D,"Then you get a boat with a leak and a crew who'll die for you. Fair trade."),
 N("c",NA,"The singer marks your palm with salt. 'The sea will remember you kindly. Mostly.'"),
 N("d",NA,"A captain tosses you a sword-belt. 'We pay on time. We ask questions never.'")],
 "After the wreck meeting (fl_sea_wreck)","Reefborn diver",need=["fl_sea.truce|fl_sea.sold_out",ENC(f)])
F("qd_fac_sea_turn",f,"turn","Act 5 option route. The sea route to the tomb: with a truce all three sail, with one group one ship.",[
 N("a",D,"You want to reach the tomb by sea. There's a way. Nobody comes back from it, they say. They also said that about the vault.",options=[
   O("Sail.","b",set=S(f,"turn")+["fl_sea.route_open"])]),
 N("b",NA,"At dawn the boats push off. However many there are, they go together.")],
 "Act 4 to 5, once sworn","Reefborn diver",need=S(f,"oath")+["act4.districts_dark"])

# ---------- write ----------
for e in ERR: print("LINT",e)
assert not ERR
OUTD=os.path.join(HERE,"quest_talk")
# lib.write writes every conversation queued in this run (only this file's)
write([OUTD,"/mnt/project-files/v9-plan/scripts/quest_talk"],"Faction line dialogue, batch 2: when each file plays","PLAY_WHEN_factions.md")
idx={}
for fid,fac,stp,when in L: idx.setdefault("q_faction_"+fac,[]).append(fid)
json.dump({"draft":True,"about":"Quest id -> dialogue files that carry its missing steps. 'bridge': steps an existing faction_lines file already covers, as either-checks for quests.py.","quests":idx,"bridge":FL_BRIDGE},open(os.path.join(OUTD,"index_batch2.json"),"w"),indent=1)
print("factions",len(idx),"files",len(L))
D=["POSITION Faction line dialogue batch 2 (Claude): OPTION, paper only. Words are DRAFT for Luna.","",
"# Faction line dialogue (v1, DRAFT): batch 2","",
"Claude, story thread, 2026-12-04. Made by `scripts/quest_talk_factions.py`; the files are in `scripts/quest_talk/` (`PLAY_WHEN_factions.md`). Goes with `story/Side_quest_dialogue_v1_OPTION.md` (batch 1).","",
"**What it fixes.** The seven faction lines that open in Acts 1 and 2 had Door, Errand, Test, Oath and Turn steps that read `quest.faction_<id>.<step>`, and nothing set them. Steps an existing `faction_lines/fl_*` file already plays are bridged: `quests.py` reads them as either-checks (below). Every other step gets a new beat here. Verdant Kin was already complete.","",
"## Bridged steps (existing files)","","| Faction | Step | Also done by |","|---|---|---|"]
for fac,m in FL_BRIDGE.items():
    for k,v in m.items(): D.append(f"| {fac} | {k} | `{v}` |")
D+=["","## New beats","","| Faction | File | Step | When it plays |","|---|---|---|---|"]
for fid,fac,stp,when in L: D.append(f"| {fac} | `{fid}` | {stp} | {when} |")
D+=["","## New flags and hooks","",
"- Test beats for the Windborne and the Grove Wardens play only without the companion (`!companion.rhen.recruited`, `!companion.kaelin.recruited`). With them, the companion arc scenes should set `companion.rhen.herd_rights` and `companion.kaelin.shard_test` (BUILD HOOK, companion thread). The oath beats accept either.",
"- `fl_guard.held=<district>` (Guard turn), `fl_syndicate.name=<name>` and `fl_syndicate.routes=<way>`, `fl_sea.first`, `fl_sea.sworn`, `fl_sea.route_open`, `fl_windborne.rights`, `fl_windborne.rider_saved` or `.mount_taken`, `fl_houses.paid_wounded`.",
"- The Act 4 turns need `act4.districts_dark`, as in batch 1.","",
"## Not dialogue gaps","",
"- The faction gates' earned steps (`gate.<id>` watch, dive and errand) and the work board's `work.first_paid` are set by systems (the gates task and the work board), not by talk.",""]
open(os.path.join(ROOT,"story","Faction_line_dialogue_v1_OPTION.md"),"w").write("\n".join(D))
