# Azure Expanse story layer, part 3: road-event lines for the quests thread's 21 roadside world events (game patch 0022,
# tools/gen_road_events.py, data/world/road_events.json). 2026-12-04.
# Per event id: line (posted at start), done, lost (where the event can be lost) replace the DRAFT wording, and new
# barks: who (the person the lines name), ask (they call out as the player comes near), thanks (after done).
# Plus companion reactions by event kind (caravan, migration, cult_patrol, weather): start and done.
import os, re, sys, json
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import BAD, no_three
HERE=os.path.dirname(os.path.abspath(__file__)); ROOT=os.path.dirname(HERE)
X=BAD+[re.compile(p,re.I) for p in [r"\bfavou?r\b",r"\bcolou?r\b",r"\bcombo\b",r"\bblood\b",r"\bposture\b",r"\b(north|south|east|west)",
  r"\b(Celestial|prison|vessel|Unknown|Ramiris|regression|moons?)\b",r"\b(temperance|chastity|diligence|kindness|charity|humility|patience)\b",
  r"\b[\w']+,\s+[\w']+,\s+(and\s+|or\s+)?[\w']+\b"]]
ERR=[]
def chk(k,t,cap=150):
    try:
        for b in X: assert not b.search(t),(k,t,b.pattern[:20])
        assert "Wade" not in t,(k,t); no_three(k,t); assert len(t)<=cap,(k,len(t),t)
    except AssertionError as e: ERR.append(e.args)
E={}
def ev(id,line,done,lost,who,ask,thanks):
    for k,t in (("line",line),("done",done),("lost",lost),("ask",ask),("thanks",thanks)):
        if t: chk(f"{id}.{k}",t)
    E[id]={k:v for k,v in (("line",line),("done",done),("lost",lost),("who",who),("ask",ask),("thanks",thanks)) if v}

ev("caravan_hollowhorns","Bellowing up the road: hollowhorns have hit a caravan. The drovers are crouched behind the wagons.",
 "The hollowhorns are down. The drovers count their wagons twice and press marks into your hand.",
 "The wagons burn. The drovers who lived walk back the way they came.","Drover",
 "Don't stand in front of them! Get to the side! The side!","We'd have been flat in the road. Take this. Don't argue.")
ev("caravan_tithe","A Cult crew has stopped a merchant's wagon. They call it a tithe. The merchant's boy is on his knees.",
 "The tithe-takers are down. The merchant swears the Cult will hear of you, then thanks you anyway.",
 "The wagon is gone, and the boy with it.","Merchant",
 "Please. They've got my son. Take the wagon, just leave him.","They'll remember your face. ...So will I. Here. For the boy.")
ev("caravan_thrall_night","Lanterns ahead, going out one by one. Thralls are in a caravan's camp.",
 "The last thrall falls. Someone relights a lantern, then another.","By the time you leave, no lantern is lit.","Caravan guard",
 "Light! Bring a light! They're in the tents!","Stay till morning? Nobody here is going to sleep.")
ev("caravan_towpath","Brinejaws have come up the bank at a towed barge. The towmen are swinging boathooks.",
 "The brinejaws slide back into the river, the ones that can. The towmen cheer you hoarse.",
 "The barge drifts off downriver with nobody on the rope.","Towman",
 "Pull them up the bank! They're slow when they're dry!","Ride the barge with us any time. Free. Forever.")
ev("caravan_axle","A trader's cart sits nose-down with a snapped axle. She is trying to lift it alone.",
 "The cart rolls again. She gives you what she can spare and promises a good word in the city.","","Trader",
 "Don't just watch. Grab the other end.","You've got a back on you. I'll tell the yard you're good for it.")
ev("migration_rimebacks","The rimebacks are coming down off the high snow, the whole tribe. A herders' camp is in their path.",
 "The tribe turns back up the slope. The herders strike camp before it changes its mind.",
 "The camp is trampled flat. The herders are on the ridge, watching it go.","Herder",
 "Turn the lead one and the rest follow! Don't fight them all!","We'll camp lower next winter. Much lower.")
ev("migration_stiltwings","Stiltwings by the hundred, stepping through the shallows toward the far lake. They don't look at you. Let them pass.",
 "The last stiltwing steps out of the water and the lake goes still.","","","","")
ev("migration_hollowhorn_herd","A hollowhorn herd is crossing the highway. It goes on forever. Strike one and the whole herd turns.",
 "The herd has crossed. The road is a churned brown ribbon, and quiet.","","","","")
ev("migration_bear_wake","Bears woken early from their dens have come down starving to the road. They've found a woodcutters' cart.",
 "The bears are down. The woodcutters won't walk this road again before spring.",
 "The cart lies on its side. The woodcutters are gone into the trees.","Woodcutter",
 "Up the tree! No, they climb! Down! Run!","Spring. We'll come back in spring. With more of us.")
ev("cult_patrol","Hooded riders on the road ahead, a Cult patrol. They have seen you.",
 "The patrol is down. Someone will miss them at the next shrine.","","","","")
ev("cult_prisoners","A Cult cart rattles past with people chained in the back. Its guards walk beside it.",
 "The chains come off. The prisoners scatter toward the city without a word, and one comes back to say thank you.",
 "The cart is gone, and the people in it.","Prisoner",
 "Help us! Please! They're taking us to the shrine!","I'll tell my mother your face. She lights a candle for every face.")
ev("cult_heralds","A herald walks the road under a Cult banner and rings a bell. A column follows him.",
 "The bell is quiet. Nobody follows it now.","The bell rings on down the road, and the column grows.","Herald",
 "Walk with us. The end is kind. The end is coming anyway.","")
ev("cult_patrol_passing","Hooves in the fog, a lot of them. A Cult column. They haven't seen you. Get off the road and let it pass.",
 "The column has passed. You hear it for a long time after.","","","","")
ev("storm_fire","Lightning has struck a hay wagon. The fire is spreading to the next, and the horses are screaming.",
 "The fire's out. The farmers lost a wagon and kept the rest.","The wagons are ash. The horses broke loose and ran.","Farmer",
 "The horses! Cut the horses loose!","One wagon. We can lose one wagon. Thank you.")
ev("dry_grassfire","A grassfire is racing across the dry plain toward a drovers' camp, pushed by the wind.",
 "The fire burns out against the road. The camp is black at the edges and whole in the middle.",
 "The camp is gone. The drovers stand on the road with what they carried.","Drover",
 "Burn a line! Wet the tents! Anything!","Whole in the middle. That's all a body asks.")
ev("fog_ambush","The fog has swallowed the road. Something is breathing in it, more than one something.",
 "They're down. The fog doesn't feel any thinner.","","","","")
ev("flooded_ford","The rain has the ford running high. A family is stuck on the far bank with a mule that won't go in.",
 "Everyone is across, mule included. They're soaked through and laughing.","","Grandmother",
 "Don't stand there gawping. Take the mule. I'll take the children.","Soaked to the bone and still alive. That's a good day on this road.")
ev("fog_lost","A voice in the fog, calling a name over and over. A shepherd has lost the road and her boy.",
 "You find the boy sitting on a milestone, very cross. His mother can't stop holding him.","","Shepherd",
 "Have you seen a boy? This high? Red hood? Please.","He'll be grounded till he's forty. Thank you. Thank you.")
ev("snow_stranded","A sledge has gone over in the snow and its people are huddled behind it. Rimebacks are circling.",
 "The rimebacks are down. You get the sledge upright and its people moving.",
 "The sledge is half buried. Nobody is behind it any more.","Sledge driver",
 "They're circling! Get between us and them!","Ride with us to the next fire. You've earned the warm side.")
ev("storm_warden_hunt","Lightning shows a Warden on the road with its pack, hunting in the storm. It has seen you and it will not stop.",
 "The Warden is down. It never once gave ground.","","Warden",
 "You. Human. Stand and be measured, or be run down.","")
ev("refugees_hunted","People from a burned settlement on the road with what they could carry. A Hulk is following them.",
 "The Hulk is down. The refugees walk on toward the city, faster now.",
 "You find the refugees' bundles on the road later. Only the bundles.","Refugee",
 "It's been behind us since the river! It doesn't stop!","Is the city taking people? Tell me the city's taking people.")

K={"caravan":{
   "saiya":{"start":"Somebody's having a worse day than us. Let's go spoil theirs.","done":"Check they've still got their purse. People get robbed twice on bad days."},
   "rhen":{"start":"Wagons under attack! Ride!","done":"They'll make it now. The road's clear."},
   "kaelin":{"start":"They need help! Come on!","done":"Everyone's all right. I think everyone's all right."},
   "lirael":{"start":"People hurt ahead. Hurry.","done":"Let me see to the hurt ones before we go."},
   "wade":{"start":"He's already running toward the wagons.","done":"He helps a drover back to his feet without a word."}},
 "migration":{
   "saiya":{"start":"Big animals, lots of them. I say we let them have the road.","done":"Well. That was a lot of animal."},
   "rhen":{"start":"A herd on the move. Don't spook them. Let them pass or turn the lead.","done":"Gone over the rise. The road's ours again."},
   "kaelin":{"start":"Look how many there are. Where are they all going?","done":"They didn't even notice us. I don't know if that's good."},
   "lirael":{"start":"They're only moving with the season. Give them room.","done":"Safe travels to them. And to us."},
   "wade":{"start":"He stops at the roadside and waits with his arms folded.","done":"He steps back onto the churned road."}},
 "cult_patrol":{
   "saiya":{"start":"Hoods on the road. The best kind of trouble.","done":"One less patrol. The shrines will notice."},
   "rhen":{"start":"Cult riders. Keep your head down or draw.","done":"They won't report back. Good."},
   "kaelin":{"start":"Cultists. Should we hide? We should hide. Or not?","done":"They had people with them. They had people."},
   "lirael":{"start":"Cult on the road. If they have prisoners, the prisoners first.","done":"The road's clean of them. For now."},
   "wade":{"start":"His hand settles on his sword hilt and stays there.","done":"He kicks the fallen bell into the ditch."}},
 "weather":{
   "saiya":{"start":"Of course. Weather. On top of everything.","done":"I'm soaked. I'm cold. We won. In that order."},
   "rhen":{"start":"The sky's turned. Mind your footing.","done":"Storm's moving on. So should we."},
   "kaelin":{"start":"I can't see anything. Stay close to me?","done":"It's clearing. It's actually clearing."},
   "lirael":{"start":"The weather's turned on someone. Listen.","done":"Everyone's out of it. Let's go before it turns again."},
   "wade":{"start":"He pulls his cloak tight and heads into it.","done":"He wrings out his cloak and keeps walking."}}}
for kind,cs in K.items():
    for c,e in cs.items():
        for k,t in e.items(): chk(f"{kind}.{c}.{k}",t)
for e in ERR: print("LINT",e)
assert not ERR, len(ERR)
json.dump({"draft":True,"about":("Road event lines [DRAFT - Claude 2026-12-04] for data/world/road_events.json (quests thread 0022). "
  "events: per id, line/done/lost replace the DRAFT wording; who is the person the lines name; ask is their call as the "
  "player comes within 25 m; thanks plays after done. companions: by event kind, start and done. Wade's are gestures."),
  "events":E,"companions":K},open(os.path.join(HERE,"text","road_event_lines.json"),"w"),indent=1,ensure_ascii=False)
n=sum(len(v)-(1 if "who" in v else 0) for v in E.values())+sum(len(e) for cs in K.values() for e in cs.values())
print("events",len(E),"lines",n)
