# Guarded places: an honest way in, an earned way, and back ways (pay, sneak, force), each back way bringing a reckoning on the way out.
# The same consequence logic as the Rabbit Folk [Oriid Direct - 15:50 - 12/02/2026]. Note: Claude/story/Guarded_places_v1_OPTION.md.
import json, os
from lib import N,O,conv,write
G=[
 dict(id="windborne",place="windborne_camp",where="endless_reach",name="The Windborne camp",inside="the Clan's horse lines and the elders' fire",
   faction="windborne",honest="ws.standing.windborne>=trusted|companion.rhen.recruited",keeper=("Hadda Rhenmark","rider-captain of Rhen's Clan"),
   welcome="Ride in. Rhen's word, or your own, is good at this fire.",refuse="You're nobody yet. Nobody sleeps in the lines.",
   earn=("Ride a night watch on the herd. If it's all still there at dawn, so are you.","herd watch","clan.earn.watch"),
   helper=("Arlo","a herd boy who wants marks more than he wants the Clan's good opinion",150,"Hundred and fifty. I'll leave the rope down on the far side, and I never saw you."),
   sneak="Ride in downwind at night. The horses smell a stranger before any rider sees one.",
   heard=("Night rider","The horses knew you before I did. So does everyone now."),
   force="Cut the line ropes and ride through the riders.",
   reck=("Hadda Rhenmark","The plain is wide, and we ride it better than you. You came into our lines without asking.",
     ("Fight me. One rider, one blade.","duel","Clans settle it face to face. Win, and you're owed a seat. Lose, and you walk home."),
     ("I'll pay the death-price.","fine","Four hundred, to the families on the watch you shamed.",400),
     ("Arlo did nothing but take my money. Leave him out of it.","speak","Then he keeps his horse. You keep the debt."),
     ("Ride.","run","Ride, then. We'll know your dust from now on."))),
 dict(id="reefborn",place="reefborn_village",where="azure_shallows",name="The Reefborn stilts",inside="the stilt houses and the net halls over the warm pools",
   faction="sea",honest="ws.standing.sea>=wary|quest.rq_sea_4.done",keeper=("Mother Sela","keeper of the nets"),
   welcome="Come up the ladder. Wipe your feet, it's salt on salt.",refuse="The ladder's pulled up for people we don't know.",
   earn=("Dive the bell net and bring up what the storm put in it.","bell net","reef.earn.dive"),
   helper=("Odo","a ferryman with a flat boat and no loyalty to anyone dry",100,"A hundred, and I row you in under the stilts at the turn of the tide."),
   sneak="Swim in under the stilts at night. The nets carry every splash to the bells.",
   heard=("Net-watcher","The bells rang. They only ring for fish and fools."),
   force="Cut the nets and climb the pilings.",
   reck=("Mother Sela","Low tide, and you're standing in our nets. Everyone in the village is watching you stand there.",
     ("I'll mend what I cut, with my own hands.","duel","A week on the nets. You'll learn what they cost."),
     ("I'll pay for the nets.","fine","Two hundred. Nets don't grow on the reef.",200),
     ("Odo only rowed. Don't put him ashore for me.","speak","Then he rows for us for a month without pay. Your word on it."),
     ("Swim for it.","run","She doesn't stop you. The ladders come up behind you, every one."))),
 dict(id="flame",place="old_castle_halls",where="old_castle_town",name="The Old Castle's knight halls",inside="the Veiled Flame's halls under the King's house",
   faction="veiled_flame",honest="veiled_flame.invited",keeper=("Ser Mirela Vost","a quiet knight of the Veiled Flame"),
   welcome="You were asked for. Leave your noise at the gate.",refuse="This is the King's house. You were never here, and you won't be.",
   earn=("Keep a watch we set you, and tell no one. If it holds a month, we'll ask for you.","silent watch","flame.earn.watch"),
   helper=("Bram","a squire who owes dice money in Dustveil",250,"Two hundred and fifty. The chapel stair, after the third bell. If they catch you, I've never met you."),
   sneak="Climb the chapel roof at night. The Flame keeps no guards you can see.",
   heard=("Veiled knight","She doesn't draw. She just stands in the doorway you were going to use."),
   force="Go through the King's gate guards.",
   reck=("Ser Mirela Vost","You walked our halls uninvited. We don't arrest people. We remember them.",
     ("I'll swear your silence, and keep it.","duel","Swear, and you carry our secret like a stone in your boot. We'll test it."),
     ("Name your price.","fine","We don't take coin. We take a favour, when we choose.",0),
     ("Bram was just a door. Leave him be.","speak","Then you'll owe us his debt too. He'll never know what you did."),
     ("Run.","run","Run. You'll find our mark on your door by morning."))),
 dict(id="vaults",place="council_vaults",where="civic_heart",name="The Council Hall vaults",inside="the record vaults under the Council Hall",
   faction="council",honest="council.writ",keeper=("Sergeant Ilse Dorn","the vault stair's Guard sergeant"),
   welcome="Writ's in order. Sign the book, touch nothing you weren't sent for.",refuse="No writ, no stair. That's the law, and I'm the law on this stair.",
   earn=("Do the Council's errand and they'll write you a writ.","council errand","council.earn.errand"),
   helper=("Wen","a records clerk paid by the line and badly",200,"Two hundred. The ledger door, during the night count. I'll be counting very slowly."),
   sneak="Pick the vault locks at night. The stair bell rings if a door opens out of turn.",
   heard=("Vault guard","Bell's rung. Stay where you are."),
   force="Break the vault door.",
   reck=("Sergeant Ilse Dorn","You came up out of my vaults without signing my book. That's a warrant, unless you give me a reason it isn't.",
     ("I'll go to the hearing.","duel","Council Hall, tomorrow. Bring a better story than this one."),
     ("Here's a reason.","fine","Three hundred buys my bad memory. Not a mark less.",300),
     ("The clerk didn't know what I was after. Charge me.","speak","Then the clerk goes home and you take the warrant."),
     ("Run.","run","Run, then. Every Guard post in the Heart will have your face by the noon bell."))),
]
DATA={"draft":True,"schemaVersion":1,"about":"Guarded places with an honest way in, an earned way, and back ways. Back ways (pay, sneak heard, force) bring a reckoning on the way out. Same logic as the Rabbit Folk (Claude/story/Rabbit_Folk_access_v1_OPTION.md). The Rabbit Folk are the only ones who read the private Heart; these places read Standing, quests and the law.","places":[]}
for g in G:
    i=g["id"]; kn,kt=g["keeper"]
    conv(f"gate_{i}_door",f"{g['name']}: the keeper reads Standing. Honest: {g['honest']}.","door",[
     N("door",kn,f"Who are you, and who sent you?",options=[
      O("You know me.","welcome",need=[g["honest"]],set=[f"ws.gate.{i}=welcome"]),
      O("Nobody. I'm asking.","refused",need=["!"+g["honest"].split("|")[0]],set=[f"ws.gate.{i}=refused"])]),
     N("welcome",kn,g["welcome"]),
     N("refused",kn,g["refuse"],next="earn"),
     N("earn",kn,"There is one way in for someone like you. "+g["earn"][0],options=[
      O("I'll do it.","took",set=[g["earn"][2]]),O("Not today.","bye")]),
     N("took",kn,"Then do it, and come back."),N("bye",kn,"The answer will be the same tomorrow.")],
     f"{g['where']}","At the way into "+g["inside"],kn)
    hn,hw,price,hl=g["helper"]
    conv(f"gate_{i}_pay",f"{g['name']}: {hn}, {hw}. The paid back way.","offer",[
     N("offer",hn,hl,options=[
      O(f"{price}. Done.","paid",set=[f"gate.{i}.paid",f"ws.gate.{i}.route=paid"]),
      O("Keep quiet, or I'll make sure they hear your name.","threat",set=[f"gate.{i}.paid",f"gate.{i}.threatened",f"ws.gate.{i}.route=paid"],heart="evil"),
      O("No.","no")]),
     N("paid",hn,"Don't come out the way you went in. They always check that way first."),
     N("threat",hn,"He goes pale. He does it anyway."),
     N("no",hn,"Then good luck at the front.")],
     f"{g['where']}","Near "+g["inside"]+", after a refusal (or any time)",hn)
    who,line=g["heard"]
    conv(f"gate_{i}_heard",f"{g['name']}: a sneaking player is caught. The player can still run on.","heard",[
     N("heard",who,line)],
     f"{g['where']}","Detected while sneaking into "+g["inside"],who)   # the game's StealthGates sets gate.<id>.heard; the game file wins (talk sync 12/04)
    rn,rl,a,b,c,d=g["reck"]
    conv(f"gate_{i}_reckoning",f"{g['name']}: the reckoning on the way out after a back way. Major choice row {43+len(DATA['places'])}.","wait",[
     N("wait",rn,rl,options=[
      O(a[0],"a",set=[f"ws.gate.{i}=sentenced"],heart="good",major=43+len(DATA['places'])),
      O(b[0],"b",set=[f"ws.gate.{i}=paid_off",f"gate.{i}.fine"]),
      O(c[0],"c",need=[f"gate.{i}.paid"],set=[f"ws.gate.{i}.helper=spared"],heart="good",major=43+len(DATA['places'])),
      O("Leave the one who helped me to you.","sell",need=[f"gate.{i}.paid"],set=[f"ws.gate.{i}.helper=punished"],heart="evil",major=43+len(DATA['places'])),
      O(d[0],"run",set=[f"ws.gate.{i}=hostile"])]),
     N("a",rn,a[2]),N("b",rn,b[2]),N("c",rn,c[2]),
     N("sell",rn,f"{hn} is taken away. They don't look back at you."),N("run",rn,d[2])],
     f"{g['where']}","Leaving "+g["inside"]+" after a paid, heard or forced way in",rn)
    DATA["places"].append({"id":i,"place":g["place"],"where":g["where"],"name":g["name"],"inside":g["inside"],"faction":g["faction"],
      "honest":g["honest"],"earned":{"task":g["earn"][1],"flag":g["earn"][2],"then":f"ws.gate.{i}=welcome"},
      "back":{"pay":{"who":hn,"price":price,"talk":f"gate_{i}_pay"},"sneak":{"how":g["sneak"],"heard":f"gate_{i}_heard","flag":f"gate.{i}.heard"},"force":{"how":g["force"],"flag":f"gate.{i}.forced"}},
      "reckoning":{"talk":f"gate_{i}_reckoning","when":f"leaving after gate.{i}.paid, gate.{i}.heard or gate.{i}.forced","fine":b[3],"major_choice":43+len(DATA['places'])},
      "values":{f"ws.gate.{i}":"welcome | refused | sentenced | paid_off | hostile",f"ws.gate.{i}.route":"paid | sneak | force",f"ws.gate.{i}.helper":"spared | punished"},
      "cleanSneak":"A sneak never heard costs nothing."})
write(["/mnt/project-files/v9-plan/scripts/guarded_places","/home/user/oriid-s-obsidian-library/Claude/scripts/guarded_places"],"Guarded places: when each conversation plays","PLAY_WHEN.md")
for d in ["places","/mnt/project-files/v9-plan/scripts/places"]:   # a spec, not a talk (game thread keeps it at data/places/gates.json)
    os.makedirs(d,exist_ok=True); json.dump(DATA,open(d+"/gates.json","w"),indent=1,ensure_ascii=False)
