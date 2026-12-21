# The ending slides: what became of everyone, after each of the nine endings. 2026-12-04, story thread. DRAFT.
# Each slide is a one- or two-line narration talk file (es_*.json) with a file-level need. Slides sit in groups; the game
# shows the FIRST playable slide of each group (EndingRun.Slides), so a group's slides go from most particular to most
# general. data/endings/epilogue_slides.json names the groups each ending shows, in order. They play after the Epilogue
# scenes and before the last image (Redemption and the Iron Seal: after their short Epilogue; Damnation and the
# Unmaking: after their cutscene, just the open and the turn).
# Reads only flags that exist: ws.ending / ws.ending.cycle / ws.leader / ws.seal.vessel / ws.rf_state / ws.wade_branch,
# companion.<id>.recruited|dead|left|loyal, romance.<id>, pq.<id>.<choice>, ending.ascender=saiya,
# ending.sacrificed.companions, warden.<id>.met, warden.ysgar.worthy, warden.captains_burned, rf.blood.
import os, re, sys, json
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import N, conv, write, BAD, no_three, OUT
HERE=os.path.dirname(os.path.abspath(__file__))
X=BAD+[re.compile(p,re.I) for p in [r"\bfavou?r",r"\bcolou?r",r"\bcombo\b",r"\bblood",r"\bposture\b",r"\blamp-?bearer\b",
  r"\b(north|south|east|west)",r"\b(Celestial|prison|vessel|Unknown|Ramiris|regression)\b",
  r"\b(temperance|chastity|diligence|kindness|charity|humility|patience)\b",r"\b[\w']+,\s+[\w']+,\s+(and\s+|or\s+)?[\w']+\b"]]
ERR=[]
def lint(k,t):
    try:
        for b in X: assert not b.search(t),(k,t,b.pattern[:24])
        no_three(k,t); assert len(t)<=170,(k,len(t),t)
    except AssertionError as e: ERR.append(e.args)

CY=["ascension","saiyas_ascension","the_watch","the_parting","redemption","iron_seal","damnation","the_unmaking","the_final_king"]
def cyc(*c): return "|".join("ws.ending.cycle="+x for x in c)
LIGHT=cyc("ascension","saiyas_ascension","the_final_king"); SEAL=cyc("the_watch","the_parting")
RED=cyc("redemption"); IRON=cyc("iron_seal")
GROUPS={}; ORDER={}
def slide(group,sid,need,*lines,art=""):
    fid=f"es_{group}_{sid}"
    nodes=[]
    for i,t in enumerate(lines):
        lint(fid,t); nodes.append(N(f"n{i}","Narration",t,next=f"n{i+1}" if i+1<len(lines) else None))
    conv(fid,f"Ending slide, group {group}: {sid}."+(f" Art: {art}." if art else ""),"n0",nodes,"Ending slides","After the Epilogue scenes (EndingRun.Slides)","Narration",need=need)
    GROUPS.setdefault(group,[]).append(fid)

# ---- open: the ending's title slide
OPEN={
 "ascension":("Ascension","The second moon went clear, then faded. Over the Reach a pale tear crosses the sky, a little fainter every week."),
 "saiyas_ascension":("Saiya's Ascension","She climbed with the First King's light. The second moon came apart behind her and never came back."),
 "the_watch":("The Watch","The second moon came back with a fine white seam, closed. Someone has to keep it closed. Someone does."),
 "the_parting":("The Parting","The seam held. Someone you love chose to hold it, and paid with the thing that made them strange."),
 "redemption":("Redemption","You walked into the dark with empty hands and came out with less. The seam is grey. It holds."),
 "iron_seal":("The Iron Seal","The second moon hangs black, a hole in the stars. The price was other people."),
 "damnation":("Damnation","Half the city's lamps went out to buy the end. They never came back on. Neither did you."),
 "the_unmaking":("The Unmaking","Nothing answered at the window. It stopped playing. Then it all began again."),
 "the_final_king":("The Final King","Seven lives. Seven endings. This time it ends for good, and the morning is only morning."),
}
for c,(title,line) in OPEN.items(): slide("open",c,["ws.ending.cycle="+c],title+".",line,art=f"the ending's key frame ({c})")

# ---- the city
slide("city","temp",["ws.ending=temp"],"Priests still walk somewhere in the city. Each day one more Ring lamp goes out, until every one of them is found.")
slide("city","iron",[IRON],"The lamps burn in every district. They burn cold. The streets are very clean. Nobody stays out after dark.")
slide("city","redemption",[RED],"The lamps come back slowly, one district at a time. People light them by hand and argue about whose turn it is.")
slide("city","crown",["ws.leader=crown"],"A crown sits in the Citadel again. The Ring rebuilds its bunks with real roofs, and the crown pays for the slate.")
slide("city","council",["ws.leader=council"],"The Council Hall argues every day until dark. The Ring rebuilds its bunks with real roofs while they argue.")
slide("city","lit",[],"Every district is lit. There is a festival every evening for a week, and then, at last, an ordinary morning.")

# ---- the city works the player funded (city_works_story.py; quests thread's works.<id>.<n>, works.given, works.patron)
CW=json.load(open(os.path.join(HERE,"text","city_works_lines.json")))["slides"]
slide("works","patron_iron",["works.patron",IRON],CW["patron_iron"])
slide("works","patron",["works.patron"],CW["patron"])
slide("works","given_iron",["works.given",IRON],CW["given_iron"])
for wid,top in [("mending",3),("lamps",3),("walls",3),("wells",3),("market",3),("harbour",3),("roads",3),("archive",2)]:
    slide("works",wid,[f"works.{wid}.{top}"],CW[wid])
slide("works","given",["works.given"],CW["given"])

# ---- the Rabbit Folk
slide("rabbit","iron",[IRON],"The Warrens closed their gates for good. The bell at the stair still hangs there. Nobody answers it.")
slide("rabbit","answer",[LIGHT,"!rf.blood"],"The Rabbit Folk know now what the First King changed in them. It's an answer. It isn't a cure, and they say that's fine.")
slide("rabbit","listener",[RED],"A Listener came to the Ring once. She listened to your heart for a long minute, then left without a word.")
slide("rabbit","open",["ws.rf_state=open"],"The Warrens' gate stays open. Rabbit Folk sell at the Ring on market days and stare right back at the people staring.")

# ---- the Cult
slide("cult","iron",[IRON],"You killed Cassius and took his place at the rite. Nobody calls it that out loud.")
slide("cult","stone",[LIGHT],"The thralls in the regions turned to white stone over three days. Children dare each other to touch them.")
slide("cult","hoods",[],"With Cassius dead at the door, the hoods came off the roads. Some of the faces under them were neighbours.")

# ---- the Wardens and Ysgar's cloth
slide("wardens","cloth_light",["warden.ysgar.worthy",LIGHT],"Ysgar's cloth is tied on your weapon. It was there in the last light, and it's there now.")
slide("wardens","cloth_iron",["warden.ysgar.worthy",IRON],"Ysgar's cloth hangs over your door. Nobody else touches it.")
slide("wardens","cloth_red",["warden.ysgar.worthy",RED],"You tied Ysgar's cloth to a post over the plaza. Children ask what it's for. You tell them about a wolf.")
slide("wardens","burned",["warden.captains_burned"],"The captains' weapons burned in the Lumen Ring. The Guard kept Korrund's shield and hung it on the Spine gate.")
slide("wardens","fell",["warden.ysgar.met|warden.hessa.met|warden.korrund.met"],"Every Warden fell where it stood when Cassius died. Not one of them ran.")

# ---- the companions. Order inside each: dead, given to the iron ring, the stair, the seal, left, love, cold ending,
# their personal quest's choice, then plain.
def comp(cid,name,dead,iron_token,left,love,love_red,love_iron,cold,pq,plain,vessel=None,ascender=None):
    g="comp_"+cid; R=f"companion.{cid}.recruited"
    slide(g,"dead",[R,f"companion.{cid}.dead"],dead)
    slide(g,"iron_token",[R,"ending.sacrificed.companions",IRON],iron_token)
    if ascender: slide(g,"ascender",[R,"ending.ascender=saiya"],ascender)
    if vessel: slide(g,"vessel",[R,f"ws.seal.vessel={cid}",SEAL],vessel)
    slide(g,"left",[R,f"companion.{cid}.left"],left)
    slide(g,"love_iron",[R,f"romance.{cid}",IRON],love_iron)
    slide(g,"love_red",[R,f"romance.{cid}",RED],love_red)
    slide(g,"love",[R,f"romance.{cid}"],love)
    slide(g,"iron",[R,IRON],cold)
    for k,t in pq: slide(g,"pq_"+k,[R,f"pq.{cid}.{k}"],t)
    slide(g,"plain",[R],plain)
comp("saiya","Saiya",
 dead="Saiya's cart stands at the Ring with its shutters down. Someone leaves a cake on the step every week. Nobody admits to it.",
 iron_token="An iron token sits where Saiya's cart used to stand. The shutters never opened again.",
 ascender="Saiya went up the stair and did not come down. Her cart stands at the Ring, and anyone may open it. The pin in your pocket is always warm.",
 vessel="Saiya kept her cart and lost what made her quick. She sells slower now. She says the customers like it.",
 left="Years later someone sees Saiya selling on a road far from the city. She is alone and older. She doesn't ask after you.",
 love="Saiya still keeps the cart. Most evenings she closes early and comes home, and the pin sits on the table between you.",
 love_red="Saiya stayed when your power went. She says she never liked you for it anyway.",
 love_iron="Saiya stayed a season. Then one morning the cart was gone and the pin was on your pillow.",
 cold="Saiya's cart left the Ring the week the lamps went cold. She didn't say goodbye. She sold you nothing.",
 pq=[("name","Saiya never went back to the tanks. She tells people her name twice now, so they'll remember it properly."),
     ("guard","The Guard closed the tank rooms on a kind man's word. Saiya sold cake outside the court that whole day."),
     ("hers","Once a year Saiya visits the clerk who hummed. They sit. Neither of them says much. She brings cake.")],
 plain="Saiya's cart opens at dawn and closes when she's bored. Her prices are as unfair as ever.")
comp("rhen","Rhen Windmane",
 dead="The Clans sing Rhen's name now, in the verse for riders who nearly came home. The Khaness sings it herself.",
 iron_token="An iron token hangs on a Clan tent pole where Rhen's knot should be.",
 vessel="Rhen can't ride the storms now. He rides fair weather and calls it a holiday. He notices more.",
 left="Rhen rode out past the Reach and didn't come back. The Clans say he went looking for the storms.",
 love="Whenever weather is coming, Rhen drags you up to the Spine roof to watch. Some nights it's only an excuse.",
 love_red="Rhen stayed when your power went. He taught you to read the weather the slow way, from the ground.",
 love_iron="Rhen rode out on the first clear morning. His knot is tied on your door handle. Nothing else.",
 cold="The Clans moved their camps away from the city. Rhen went with them and didn't look back.",
 pq=[("pole","The Clans sing the new verse now, about riders who nearly made it home. The Khaness still says it's the dust."),
     ("leave","Once a year Rhen rides to the Hem and ties a new knot beside the nine old ones.")],
 plain="Rhen rides the Reach with the Clans again, and turns up at your door whenever the weather looks interesting.")
comp("kaelin","Kaelin Windreed",
 dead="In the groves they keep a Shard that holds Kaelin's voice. Nobody plays it. Everybody knows where it is.",
 iron_token="An iron token lies in the grove where Kaelin used to listen.",
 vessel="Kaelin can't hear the Shards now. She sings to them anyway, the way her mother did.",
 left="Kaelin went deep into the groves. Travellers hear singing there sometimes. It might be her.",
 love="Some nights Kaelin plays you her memories. Lately they're new ones, and most of them have you in.",
 love_red="Kaelin stayed when your power went. She says the quiet suits you both.",
 love_iron="Kaelin left a Shard on your table and walked out. It holds one evening, from before.",
 cold="Kaelin stopped coming to the city. The groves keep their Shards to themselves now.",
 pq=[("faced","Kaelin and the Matron sit together in the grove most evenings. Neither of them lies to the other any more."),
     ("kept","Kaelin keeps her mother's last day to herself. Once a year she plays it alone, and comes home lighter.")],
 plain="Kaelin keeps the Shards in the groves and comes to the Ring when she wants to hear people.")
comp("lirael","Lirael Mossvein",
 dead="Something Lirael planted in the Ring flowers every spring. Nobody waters it. Nobody needs to.",
 iron_token="An iron token lies at the Verdant Heart. Nothing grows near it.",
 vessel="Lirael can't hold the Veil now. The Veil holds itself, thinner. She tends it anyway, by hand.",
 left="Lirael went home to the canopy and stayed. The healing houses send for her. She sends seeds.",
 love="Lirael planted something in the Ring the night it was lit. She checks on it every morning, and on you.",
 love_red="Lirael stayed when your power went. Growing things is slow anyway, she says. You learn to like slow.",
 love_iron="Lirael waited a season. Then she went home to the canopy and closed the healing house door behind her.",
 cold="The healing houses stopped taking city patients. Lirael never said why. She didn't need to.",
 pq=[("season","Ash saw the sea. Lirael says it was the best season of both their lives."),
     ("asked","Ash chose. Lirael still won't say what. She keeps a shell from the sea on her table.")],
 plain="Lirael runs the healing houses. Nine beds became ninety, and she has never once said she's tired.")

# ---- Wade (his own branch decides most of it)
slide("wade","bad",["ws.wade_branch=bad"],"Katrina buried Wade with his helm off. Whatever he was at the end, she wanted his face remembered.")
slide("wade","ugly",["ws.wade_branch=ugly"],"Wade walked away before the end. On a far road a man in black plate still keeps travellers safe. Nobody learns his name.")
slide("wade","dead",["companion.wade.dead"],"Katrina keeps Wade's helm by the bed, on the left side. She has learned to sleep there again.")
slide("wade","iron_token",["ws.wade_branch=good","ending.sacrificed.companions",IRON],"An iron token sits on Katrina's step. She never opens the door to you again.")
slide("wade","iron",["ws.wade_branch=good",IRON],"Wade went home to Katrina and stopped coming to your door. Once he saluted you in the street. Only once.")
slide("wade","stair",["ws.wade_branch=good","pq.wade.stair"],"Wade sleeps on the right side of the bed again. Katrina tells the neighbours about the child on the stair until they beg her to stop.")
slide("wade","show",["ws.wade_branch=good","pq.wade.show"],"Wade showed Katrina what he is now, one day at a time. It took a year. She says it was worth the wait.")
slide("wade","home",["ws.wade_branch=good"],"Wade went home. Katrina opened the door before he could knock.")

# ---- the player
slide("player","final_king",[cyc("the_final_king")],"Seven lives, and this the last. You wake in the morning and nothing starts over.")
slide("player","ascension",[cyc("ascension")],"You came down the stair with five powers of the seven and a quieter heart. People who knew you say you're changed. Nobody can say how.")
slide("player","saiya",[cyc("saiyas_ascension")],"You kept all seven powers. Saiya paid for them a long time ago, and never once sent you the bill.")
slide("player","watch",[cyc("the_watch")],"Your power burned out keeping the seal. You carry a lamp now, like everyone else. It's enough.")
slide("player","parting",[cyc("the_parting")],"You kept every power you earned. Someone else paid for the seal. You visit them most evenings.")
slide("player","redemption",[RED],"Your power burned out, and the rot went with it. The Records still remember what you did. So do you.")
slide("player","iron",[IRON],"You rule what's left through the Veiled Flame. Guards salute you. Crowds go quiet when you pass.")

# ---- the turn: the rebirth framing, last before the credits (none after the Final King)
TURN={
 "ascension":"Behind the credits a festival is starting again. You'll remember this one. Dawnlight will wait for you there.",
 "saiyas_ascension":"Behind the credits a festival is starting again. A cart will be open early. Aqua will wait for you there.",
 "the_watch":"Behind the credits a festival is starting again, and your power with it. Volt will wait for you there.",
 "the_parting":"Behind the credits a festival is starting again. Everyone will be whole. Hoarfrost will wait for you there.",
 "redemption":"Behind the credits a festival is starting again. The slate is clean in a way it never was. Draw will wait for you there.",
 "iron_seal":"Behind the credits a festival is starting again. Nobody will know what you did. You will. Thrum will wait for you there.",
 "damnation":"The save is over. Somewhere a festival is starting without you. Pyre will wait there, if you begin again.",
 "the_unmaking":"It stopped playing. It will start again. This time you know a little more about the rules.",
 "the_final_king":"No festival waits behind this one. Tomorrow is only tomorrow.",
}
for c,t in TURN.items(): slide("turn",c,["ws.ending.cycle="+c],t)

FULL=["open","city","works","rabbit","cult","wardens","comp_saiya","comp_rhen","comp_kaelin","comp_lirael","wade","player","turn"]
for c in CY: ORDER[c]=FULL
ORDER["damnation"]=["open","turn"]; ORDER["the_unmaking"]=["open","turn"]

for e in ERR: print("LINT",e)
assert not ERR, len(ERR)
OUTD=os.path.join(HERE,"endings_slides")
write([OUTD],"Ending slides: when each plays","PLAY_WHEN.md")
json.dump({"draft":True,"about":("Ending slides [DRAFT - Claude story thread 2026-12-04]. For each ending (ws.ending.cycle), the slide "
  "groups in order. A group shows its FIRST playable file (file-level need) and nothing if none is playable. Slides play after "
  "the Epilogue scenes and before the last image; for Damnation and the Unmaking, after the ending cutscene."),
  "order":ORDER,"groups":GROUPS},open(os.path.join(HERE,"endings","epilogue_slides.json"),"w"),indent=1,ensure_ascii=False)
print("groups",len(GROUPS),"slides",sum(len(v) for v in GROUPS.values()))
